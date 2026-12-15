using ProfilCam.Interchange;

namespace ProfilCam.Core.Model;

public enum IssueSeverity
{
    Warning,
    Error,
}

public sealed record ValidationIssue(IssueSeverity Severity, string Where, string Message)
{
    public override string ToString() => $"{(Severity == IssueSeverity.Error ? "HATA" : "UYARI")} [{Where}] {Message}";
}

/// <summary>Projeyi program üretmeden önce denetler.</summary>
public static class ProjectValidator
{
    private const double Eps = 1e-6;

    public static IReadOnlyList<ValidationIssue> Validate(Project project)
    {
        var issues = new List<ValidationIssue>();
        void Error(string where, string msg) => issues.Add(new(IssueSeverity.Error, where, msg));
        void Warn(string where, string msg) => issues.Add(new(IssueSeverity.Warning, where, msg));

        var m = project.Machine;
        if (project.Job.Bars.Count == 0)
            Error("iş", "İşte hiç bar yok.");

        for (var bi = 0; bi < project.Job.Bars.Count; bi++)
        {
            var bar = project.Job.Bars[bi];
            var bw = $"bar {bi + 1}";
            var profile = project.FindProfile(bar.ProfileId);
            if (profile is null)
            {
                Error(bw, $"Profil '{bar.ProfileId}' tanımlı değil.");
                continue;
            }
            if (bar.Length <= 0) Error(bw, "Bar boyu sıfırdan büyük olmalı.");

            foreach (var part in bar.Parts)
            {
                var pw = $"{bw} / parça {part.No}";
                if (part.Length <= 0) Error(pw, "Parça boyu sıfırdan büyük olmalı.");
                if (part.StartX < -Eps || part.EndX > bar.Length + Eps)
                    Error(pw, $"Parça bar dışında ({part.StartX}..{part.EndX}, bar {bar.Length}).");

                var ids = new HashSet<string>();
                foreach (var op in part.Operations)
                    ValidateOperation(m, profile, part, op, $"{pw} / {op.Id}", ids, Error, Warn);
            }

            ValidateClamps(m, bar, bw, Error);
        }
        return issues;
    }

    private static void ValidateOperation(MachineDefinition m, Profile profile, Part part, Operation op, string w,
        HashSet<string> ids, Action<string, string> error, Action<string, string> warn)
    {
        if (string.IsNullOrWhiteSpace(op.Id)) error(w, "İşlem kimliği boş.");
        else if (!ids.Add(op.Id)) error(w, $"İşlem kimliği '{op.Id}' tekrar ediyor.");

        if (!m.Faces.ContainsKey(op.Face))
            error(w, $"Makinede '{op.Face}' yüzeyi tanımlı değil.");

        var tool = m.FindTool(op.ToolNo);
        if (tool is null)
        {
            error(w, $"T{op.ToolNo} makinenin takım listesinde yok.");
            return;
        }
        if (op.Rpm <= 0) error(w, "Devir sıfırdan büyük olmalı.");

        switch (op)
        {
            case HoleOperation h:
                if (tool.Kind == ToolKind.Saw) error(w, "Delik testere ile açılamaz.");
                if (h.Diameter + Eps < tool.Diameter) error(w, $"Delik çapı ({h.Diameter}) takım çapından ({tool.Diameter}) küçük.");
                if (h.Depth <= 0) error(w, "Derinlik sıfırdan büyük olmalı.");
                if (h.X < 0 || h.X > part.Length) error(w, $"Delik X'i ({h.X}) parça dışında.");
                if (h.ApproachZ <= 0) warn(w, "Yaklaşma yüksekliği yüzeyin altında.");
                break;
            case SlotOperation s:
                if (tool.Kind == ToolKind.Saw) error(w, "Kanal testere ile açılamaz.");
                if (s.Depth <= 0) error(w, "Derinlik sıfırdan büyük olmalı.");
                if (Math.Min(s.X1, s.X2) < 0 || Math.Max(s.X1, s.X2) > part.Length) error(w, "Kanal parça dışında.");
                break;
            case SawCutOperation c:
                if (tool.Kind != ToolKind.Saw) error(w, $"T{tool.No} testere değil.");
                else if (tool.Diameter / 2 < profile.Height + c.Overcut)
                    error(w, $"Testere yarıçapı ({tool.Diameter / 2}) profil yüksekliği + taşmadan ({profile.Height + c.Overcut}) küçük.");
                break;
        }
    }

    private static void ValidateClamps(MachineDefinition m, Bar bar, string bw, Action<string, string> error)
    {
        var seen = new HashSet<int>();
        foreach (var c in bar.Clamps)
        {
            if (c.No < 1 || c.No > m.ClampCount) error(bw, $"Mengene {c.No} makinede yok (1..{m.ClampCount}).");
            if (!seen.Add(c.No)) error(bw, $"Mengene {c.No} iki kez kullanılmış.");
            if (c.X < m.ClampMinX - Eps || c.X > m.ClampMaxX + Eps)
                error(bw, $"Mengene {c.No} X={c.X} limit dışında ({m.ClampMinX}..{m.ClampMaxX}).");
        }
        var sorted = bar.Clamps.OrderBy(c => c.No).ToList();
        for (var i = 1; i < sorted.Count; i++)
        {
            if (sorted[i].X < sorted[i - 1].X)
                error(bw, $"Mengene {sorted[i].No}, mengene {sorted[i - 1].No}'in solunda olamaz.");
            else if (sorted[i].X - sorted[i - 1].X < m.ClampMinSpacing - Eps)
                error(bw, $"Mengene {sorted[i - 1].No} ile {sorted[i].No} arası {m.ClampMinSpacing} mm'den az.");
        }
    }
}
