namespace ProfilCam.Core.Model;

/// <summary>
/// Profil (kesit) tanımı. Faz 1'de dış ölçüler yeterli; kesit çizgisi (DXF'ten) sonraki adımlarda
/// 3D görünüm ve çarpışma için kullanılacak.
/// </summary>
public sealed record Profile
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>Makine Y yönündeki ölçü (mm).</summary>
    public double Width { get; init; }
    /// <summary>Makine Z yönündeki ölçü (mm).</summary>
    public double Height { get; init; }
    public string Material { get; init; } = "";
    /// <summary>Kesit dış çizgisi (YZ düzleminde, mm). Boş olabilir.</summary>
    public IReadOnlyList<Point2> Outline { get; init; } = [];
}

public readonly record struct Point2(double X, double Y);
