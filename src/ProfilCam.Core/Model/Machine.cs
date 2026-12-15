using ProfilCam.Interchange;

namespace ProfilCam.Core.Model;

/// <summary>
/// Bir yüzeyin makinedeki duruşu: iş mili açıları ve düzlem orijininin profil kesitindeki yeri.
/// Açılar makine kinematiğine özgüdür; simülasyon ve post aynı değerleri kullanır.
/// </summary>
public sealed record FaceSetup
{
    public double A { get; init; }
    public double C { get; init; }
    /// <summary>Orijin Y = profil genişliği × bu katsayı (0 = ön kenar, 1 = arka kenar).</summary>
    public double OriginYFactor { get; init; }
    /// <summary>Orijin Z = profil yüksekliği × bu katsayı (0 = alt, 1 = üst). Testere yüzeylerinde taşma ayrıca düşülür.</summary>
    public double OriginZFactor { get; init; }
}

public sealed record Tool
{
    public int No { get; init; }
    public string Name { get; init; } = "";
    public ToolKind Kind { get; init; }
    public double Diameter { get; init; }
    public double Length { get; init; }
    /// <summary>Boy telafi numarası. 0 ise takım numarası kullanılır.</summary>
    public int LengthOffsetNo { get; init; }

    public int EffectiveLengthOffsetNo => LengthOffsetNo > 0 ? LengthOffsetNo : No;
}

/// <summary>
/// Makine tanımı. Eksen limitleri, mengeneler, takım magazini ve yüzey açıları burada.
/// <see cref="PostParams"/> müşteriye özgü değerlerdir (Z-güvenli, park, makro no...):
/// CAM bunları hesaplamaz, ara formatta olduğu gibi post'a taşır.
/// </summary>
public sealed record MachineDefinition
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Controller { get; init; } = "fanuc";
    public int ClampCount { get; init; }
    public double ClampMinX { get; init; }
    public double ClampMaxX { get; init; }
    /// <summary>İki mengene arasındaki en küçük mesafe (mm).</summary>
    public double ClampMinSpacing { get; init; }
    public IReadOnlyDictionary<Face, FaceSetup> Faces { get; init; } = new Dictionary<Face, FaceSetup>();
    public IReadOnlyList<Tool> Tools { get; init; } = [];
    public IReadOnlyDictionary<string, string> PostParams { get; init; } = new Dictionary<string, string>();

    public Tool? FindTool(int no) => Tools.FirstOrDefault(t => t.No == no);
}
