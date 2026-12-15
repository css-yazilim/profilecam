using ProfilCam.Core.Model;
using ProfilCam.Interchange;

namespace ProfilCam.Core.Generation;

/// <summary>Proje geçerli olmadığı için program üretilemediğinde atılır.</summary>
public sealed class ProjectInvalidException(IReadOnlyList<ValidationIssue> issues)
    : Exception("Proje geçersiz:" + Environment.NewLine + string.Join(Environment.NewLine, issues))
{
    public IReadOnlyList<ValidationIssue> Issues { get; } = issues;
}

public sealed record GeneratorOptions
{
    public string GeneratorVersion { get; init; } = "0.1.0";
    /// <summary>Boşsa şimdiki zaman yazılır. Testlerde sabit değer verilir.</summary>
    public DateTimeOffset? CreatedUtc { get; init; }
    /// <summary>true ise her işlem için operationStart/operationEnd olayı yazılır.</summary>
    public bool EmitOperationMarkers { get; init; } = true;
}

/// <summary>
/// Projeden ara formatı (olay akışı) üretir. Sıra: program başı, her bar için mengene kurulumu ve
/// yükleme, her parça için takıma göre gruplanmış işlemler (her takım grubunda yüzey değişimleri),
/// program sonu. İlk takım, mengeneler konumlanmadan önce değiştirilir.
/// </summary>
public static class ProgramGenerator
{
    public static InterchangeDocument Generate(Project project, GeneratorOptions? options = null)
    {
        options ??= new GeneratorOptions();
        var issues = ProjectValidator.Validate(project);
        if (issues.Any(i => i.Severity == IssueSeverity.Error))
            throw new ProjectInvalidException(issues);

        var m = project.Machine;
        var job = project.Job;
        var e = new List<ProgramEvent>
        {
            new ProgramStartEvent
            {
                JobNo = job.No,
                JobName = job.Name,
                Description = job.Description,
                ProgramType = job.ProgramType,
                BarLength = job.Bars[0].Length,
                Params = new SortedDictionary<string, string>(m.PostParams.ToDictionary(), StringComparer.Ordinal),
            },
        };

        var usedTools = new SortedSet<int>();
        var state = new State();

        for (var bi = 0; bi < job.Bars.Count; bi++)
        {
            var bar = job.Bars[bi];
            var profile = project.FindProfile(bar.ProfileId)!;
            e.Add(new BarStartEvent
            {
                BarIndex = bi,
                ProfileId = profile.Id,
                ProfileName = profile.Name,
                Length = bar.Length,
                Width = profile.Width,
                Height = profile.Height,
            });

            var firstOp = bar.Parts.SelectMany(p => p.Operations).FirstOrDefault();
            if (firstOp is not null) ChangeTool(e, state, m.FindTool(firstOp.ToolNo)!, usedTools);

            e.Add(new ClampSetupEvent { Clamps = bar.Clamps.OrderBy(c => c.No).Select(c => new ClampPosition(c.No, c.X)).ToList() });
            e.Add(new LoadPartEvent { StopperLeft = bar.StopperLeft, StopperRight = bar.StopperRight });

            for (var pi = 0; pi < bar.Parts.Count; pi++)
            {
                var part = bar.Parts[pi];
                e.Add(new PartStartEvent { PartIndex = pi, PartNo = part.No, PartName = part.Name, Length = part.Length, StartX = part.StartX });

                foreach (var group in part.Operations.GroupBy(o => o.ToolNo))
                {
                    var tool = m.FindTool(group.Key)!;
                    ChangeTool(e, state, tool, usedTools);
                    foreach (var op in group)
                        EmitOperation(e, state, m, profile, part, tool, op, options);
                }

                e.Add(new PartEndEvent { PartIndex = pi });
            }

            if (state.SpindleOn)
            {
                e.Add(new SpindleEvent { On = false });
                state.SpindleOn = false;
                state.Rpm = 0;
            }
            state.Face = null;
            e.Add(new BarEndEvent { BarIndex = bi });
        }

        e.Add(new ProgramEndEvent());

        return new InterchangeDocument
        {
            Generator = new GeneratorInfo { Name = "ProfilCAM", Version = options.GeneratorVersion, CreatedUtc = options.CreatedUtc ?? DateTimeOffset.UtcNow },
            Machine = new MachineInfo { Id = m.Id, Name = m.Name, Controller = m.Controller },
            Tools = usedTools.Select(no => ToInfo(m.FindTool(no)!)).ToList(),
            Events = e,
        };
    }

    private sealed class State
    {
        public int? ToolNo;
        public bool SpindleOn;
        public double Rpm;
        public Face? Face;
    }

    private static ToolInfo ToInfo(Tool t) => new()
    {
        No = t.No,
        Name = t.Name,
        Kind = t.Kind,
        Diameter = t.Diameter,
        Length = t.Length,
        LengthOffsetNo = t.EffectiveLengthOffsetNo,
    };

    private static void ChangeTool(List<ProgramEvent> e, State s, Tool tool, ISet<int> used)
    {
        used.Add(tool.No);
        if (s.ToolNo == tool.No) return;
        if (s.SpindleOn)
        {
            e.Add(new SpindleEvent { On = false });
            s.SpindleOn = false;
            s.Rpm = 0;
        }
        e.Add(new ToolChangeEvent { ToolNo = tool.No });
        s.ToolNo = tool.No;
        s.Face = null;
    }

    private static void EmitOperation(List<ProgramEvent> e, State s, MachineDefinition m, Profile profile, Part part,
        Tool tool, Operation op, GeneratorOptions options)
    {
        if (!s.SpindleOn || Math.Abs(s.Rpm - op.Rpm) > 1e-9)
        {
            e.Add(new SpindleEvent { On = true, Rpm = op.Rpm, Direction = SpindleDirection.Cw });
            s.SpindleOn = true;
            s.Rpm = op.Rpm;
        }

        // Testere yüzeyinin orijini kesime göre değişir (taşma), bu yüzden her kesimde yeniden kurulur.
        if (s.Face != op.Face || op is SawCutOperation)
        {
            e.Add(SideChange(m, profile, part, tool, op));
            s.Face = op.Face;
        }

        if (options.EmitOperationMarkers)
            e.Add(new OperationStartEvent { OperationId = op.Id, Kind = op.KindName, Name = op.Name });

        e.Add(new CoolantEvent { On = true });
        switch (op)
        {
            case HoleOperation h: Toolpaths.Hole(e, h, tool); break;
            case SlotOperation sl: Toolpaths.Slot(e, sl); break;
            case SawCutOperation c: e.Add(Toolpaths.Saw(c, tool, profile, part)); break;
            default: throw new NotSupportedException($"İşlem türü desteklenmiyor: {op.GetType().Name}");
        }
        e.Add(new CoolantEvent { On = false });

        if (options.EmitOperationMarkers)
            e.Add(new OperationEndEvent { OperationId = op.Id });
    }

    internal static SideChangeEvent SideChange(MachineDefinition m, Profile profile, Part part, Tool tool, Operation op)
    {
        var fs = m.Faces[op.Face];
        var x = op.Face == Face.Tail ? part.EndX : part.StartX;
        var z = profile.Height * fs.OriginZFactor - (op is SawCutOperation c ? c.Overcut : 0);
        return new SideChangeEvent
        {
            Face = op.Face,
            A = fs.A,
            C = fs.C,
            Origin = new Point3(x, profile.Width * fs.OriginYFactor, z),
            LengthOffsetNo = tool.EffectiveLengthOffsetNo,
        };
    }
}
