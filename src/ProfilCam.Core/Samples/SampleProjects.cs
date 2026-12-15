using ProfilCam.Core.Model;
using ProfilCam.Interchange;

namespace ProfilCam.Core.Samples;

/// <summary>Örnek makine ve projeler (testler ve uygulamadaki "Örnek aç" için).</summary>
public static class SampleProjects
{
    /// <summary>
    /// Garnet 5 eksen, motorlu mengene, Fanuc. Yüzey açıları ornek_garnet.nc'den alındı.
    /// Post parametreleri müşteriye özgüdür ve buradaki değerler yalnızca örnektir.
    /// </summary>
    public static MachineDefinition Garnet5x() => new()
    {
        Id = "garnet-5x",
        Name = "Garnet 5 eksen, motorlu mengene",
        Controller = "fanuc",
        ClampCount = 8,
        ClampMinX = 0,
        ClampMaxX = 8000,
        ClampMinSpacing = 300,
        Faces = new Dictionary<Face, FaceSetup>
        {
            [Face.Top] = new() { A = 0, C = 0, OriginYFactor = 0, OriginZFactor = 1 },
            [Face.Front] = new() { A = -90, C = -180, OriginYFactor = 0, OriginZFactor = 1 },
            [Face.Back] = new() { A = 90, C = -180, OriginYFactor = 1, OriginZFactor = 1 },
            [Face.Head] = new() { A = 90, C = 90, OriginYFactor = 0, OriginZFactor = 0 },
            [Face.Tail] = new() { A = 90, C = -90, OriginYFactor = 1, OriginZFactor = 0 },
        },
        Tools =
        [
            new() { No = 4, Name = "Endmill cutter 6.5 mm", Kind = ToolKind.EndMill, Diameter = 6.5, Length = 117 },
            new() { No = 6, Name = "testere 200mm", Kind = ToolKind.Saw, Diameter = 200, Length = 0 },
        ],
        PostParams = new Dictionary<string, string>
        {
            ["program.no"] = "0001",
            ["pivotLength"] = "139.47",
            ["safeZ.mill"] = "320.5",
            ["safeZ.saw"] = "380.25",
            ["park.x"] = "2200",
            ["park.y"] = "200",
            ["park.a"] = "0",
            ["clamp.macro"] = "9003",
            ["clamp.firstVar"] = "101",
            ["clamp.openMBase"] = "110",
            ["clamp.closeMBase"] = "100",
            ["clamp.resetVars"] = "11,12,13,14",
            ["stopper.left"] = "M21",
            ["stopper.right"] = "M23",
        },
    };

    /// <summary>
    /// ornek_garnet.nc'deki iş: 60×60 profil, 1000 mm tek parça; ön, üst ve arka yüzde Ø8,5 delik
    /// (Ø6,5 freze ile), baştan ve sondan testere kesimi.
    /// </summary>
    public static Project OrnekGarnet() => new()
    {
        Machine = Garnet5x(),
        Profiles = [new Profile { Id = "P60x60", Name = "Kutu 60x60", Width = 60, Height = 60, Material = "Alüminyum" }],
        Job = new Job
        {
            No = "1",
            Name = "Örnek Garnet",
            Description = "ornek_garnet.nc ile karşılaştırma için",
            ProgramType = ProgramType.SinglePart,
            Bars =
            [
                new Bar
                {
                    ProfileId = "P60x60",
                    Length = 6000,
                    Clamps =
                    [
                        new(1, 60), new(2, 422), new(3, 6290), new(4, 6610),
                        new(5, 6930), new(6, 7250), new(7, 7570), new(8, 7890),
                    ],
                    Parts =
                    [
                        new Part
                        {
                            No = "1",
                            Name = "Parça 1",
                            Length = 1000,
                            StartX = 5,
                            Operations =
                            [
                                new HoleOperation { Id = "D1", Name = "Ön delik", Side = Face.Front, ToolNo = 4, Rpm = 6000, X = 200, Y = 21, Diameter = 8.5, Depth = 12 },
                                new HoleOperation { Id = "D2", Name = "Üst delik", Side = Face.Top, ToolNo = 4, Rpm = 6000, X = 500, Y = 21, Diameter = 8.5, Depth = 12 },
                                new HoleOperation { Id = "D3", Name = "Arka delik", Side = Face.Back, ToolNo = 4, Rpm = 6000, X = 600, Y = -19, Diameter = 8.5, Depth = 12 },
                                new SawCutOperation { Id = "K1", Name = "Baş kesim", End = CutEnd.Head, ToolNo = 6, Rpm = 4000 },
                                new SawCutOperation { Id = "K2", Name = "Son kesim", End = CutEnd.Tail, ToolNo = 6, Rpm = 4000 },
                            ],
                        },
                    ],
                },
            ],
        },
    };
}
