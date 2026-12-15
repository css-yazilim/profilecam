using ProfilCam.Core.Generation;
using ProfilCam.Core.Model;
using ProfilCam.Core.Samples;
using ProfilCam.Interchange;

namespace ProfilCam.Tests;

public class GeneratorTests
{
    internal static readonly GeneratorOptions Fixed = new()
    {
        GeneratorVersion = "0.1.0",
        CreatedUtc = new DateTimeOffset(2026, 12, 15, 0, 0, 0, TimeSpan.Zero),
    };

    private static InterchangeDocument Sample() => ProgramGenerator.Generate(SampleProjects.OrnekGarnet(), Fixed);

    [Fact]
    public void Yuzey_degisimleri_ornek_gcode_ile_ayni()
    {
        // ornek_garnet.nc: G68.2 P1 X.. Y.. Z.. I(A) J0 K(C)
        var sides = Sample().Events.OfType<SideChangeEvent>()
            .Select(s => (s.Face, s.A, s.C, s.Origin, s.LengthOffsetNo)).ToList();

        Assert.Equal(
        [
            (Face.Front, -90, -180, new Point3(5, 0, 60), 4),
            (Face.Top, 0, 0, new Point3(5, 0, 60), 4),
            (Face.Back, 90, -180, new Point3(5, 60, 60), 4),
            (Face.Head, 90, 90, new Point3(5, 0, -3), 6),
            (Face.Tail, 90, -90, new Point3(1005, 60, -3), 6),
        ], sides);
    }

    [Fact]
    public void Testere_kesimi_ornek_gcode_ile_ayni()
    {
        // G00 X0 Y173 Z0 / G01 Y100 F200 / G01 X-60 / G01 Y173 F600
        var cuts = Sample().Events.OfType<SawCutEvent>().ToList();
        Assert.Equal(2, cuts.Count);
        Assert.All(cuts, c =>
        {
            Assert.Equal(173, c.ApproachY);
            Assert.Equal(100, c.PlungeY);
            Assert.Equal(-60, c.CutLength);
            Assert.Equal(200, c.PlungeFeed);
            Assert.Equal(600, c.RetractFeed);
        });
        Assert.Equal([5.0, 1005.0], cuts.Select(c => c.CutX));
    }

    [Fact]
    public void Olay_sirasi()
    {
        var types = Sample().Events.Select(e => e.Type).ToList();
        Assert.Equal("programStart", types[0]);
        Assert.Equal("programEnd", types[^1]);
        // İlk takım mengeneler konumlanmadan önce değişir (örnekteki gibi).
        Assert.True(types.IndexOf("toolChange") < types.IndexOf("clampSetup"));
        Assert.True(types.IndexOf("clampSetup") < types.IndexOf("loadPart"));
        Assert.Equal(2, types.Count(t => t == "toolChange"));
        Assert.Equal(5, types.Count(t => t == "operationStart"));
    }

    [Fact]
    public void Mengene_kurulumu_ve_parametreler_tasinir()
    {
        var doc = Sample();
        var clamps = doc.Events.OfType<ClampSetupEvent>().Single().Clamps;
        Assert.Equal(new double[] { 60, 422, 6290, 6610, 6930, 7250, 7570, 7890 }, clamps.Select(c => c.X));

        var start = (ProgramStartEvent)doc.Events[0];
        Assert.Equal("320.5", start.Params["safeZ.mill"]);
        Assert.Equal("9003", start.Params["clamp.macro"]);
        Assert.Equal([4, 6], doc.Tools.Select(t => t.No));
    }

    [Fact]
    public void Delik_takim_cevresinde_iki_yarim_daire()
    {
        var events = Sample().Events;
        var start = events.ToList().FindIndex(e => e is OperationStartEvent { OperationId: "D2" });
        var arcs = events.Skip(start).TakeWhile(e => e is not OperationEndEvent).OfType<ArcEvent>().ToList();
        Assert.Equal(2, arcs.Count);
        Assert.All(arcs, a =>
        {
            Assert.Equal(1, a.Radius, 6); // (8.5 - 6.5) / 2
            Assert.Equal(new Point3(500, 21, -12), a.Center);
            Assert.True(a.Clockwise);
        });
    }

    [Fact]
    public void Gecersiz_proje_uretilmez()
    {
        var p = SampleProjects.OrnekGarnet();
        var bar = p.Job.Bars[0];
        var part = bar.Parts[0] with
        {
            Operations = [new HoleOperation { Id = "X", Side = Face.Top, ToolNo = 4, Rpm = 6000, X = 10, Y = 10, Diameter = 5, Depth = 3 }],
        };
        p = p with { Job = p.Job with { Bars = [bar with { Parts = [part], Clamps = [new Clamp(9, 100)] }] } };

        var ex = Assert.Throws<ProjectInvalidException>(() => ProgramGenerator.Generate(p));
        Assert.Contains(ex.Issues, i => i.Message.Contains("takım çapından"));
        Assert.Contains(ex.Issues, i => i.Message.Contains("Mengene 9 makinede yok"));
    }

    [Fact]
    public void Ornek_ara_format_altin_dosya() =>
        Golden.Check("ornek_garnet.pcev.json", EventStreamSerializer.Serialize(Sample()));
}
