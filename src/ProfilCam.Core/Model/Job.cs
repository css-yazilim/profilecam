using ProfilCam.Interchange;

namespace ProfilCam.Core.Model;

/// <summary>Bir parça: profilden kesilen boy ve üzerindeki işlemler.</summary>
public sealed record Part
{
    public string No { get; init; } = "";
    public string Name { get; init; } = "";
    public double Length { get; init; }
    /// <summary>Parçanın bar üzerindeki başlangıç X'i (G54'te, mm).</summary>
    public double StartX { get; init; }
    /// <summary>İşlemler, kullanıcının verdiği sırayla. Üretici bunları takıma göre gruplar.</summary>
    public IReadOnlyList<Operation> Operations { get; init; } = [];

    public double EndX => StartX + Length;
}

/// <summary>Mengene konumu. Mengene numaraları makine tanımındaki sırayla 1'den başlar.</summary>
public sealed record Clamp(int No, double X);

/// <summary>Bir profil boyu (bar), üzerindeki parçalar ve mengene planı.</summary>
public sealed record Bar
{
    public string ProfileId { get; init; } = "";
    public double Length { get; init; }
    public IReadOnlyList<Part> Parts { get; init; } = [];
    /// <summary>Kullanılan mengeneler ve X konumları. Otomatik yerleşim sonraki adımda gelecek.</summary>
    public IReadOnlyList<Clamp> Clamps { get; init; } = [];
    public bool StopperLeft { get; init; } = true;
    public bool StopperRight { get; init; } = true;
}

public sealed record Job
{
    public string No { get; init; } = "";
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public ProgramType ProgramType { get; init; } = ProgramType.SinglePart;
    public IReadOnlyList<Bar> Bars { get; init; } = [];
}
