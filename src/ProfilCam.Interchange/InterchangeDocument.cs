namespace ProfilCam.Interchange;

/// <summary>
/// Ara formatın kök nesnesi: CAM'in ürettiği, post-processor'ın okuduğu olay akışı.
/// Dosya uzantısı önerisi: <c>.pcev.json</c>. Birimler mm, derece, mm/dak, dev/dak.
/// </summary>
public sealed record InterchangeDocument
{
    /// <summary>Sabit biçim adı. Okuyucu başka bir ad görürse dosyayı reddeder.</summary>
    public string Format { get; init; } = FormatInfo.Name;

    /// <summary>"ana.alt" biçiminde sürüm. Ana sürüm farklıysa okuyucu reddeder; alt sürüm farkı geriye uyumludur.</summary>
    public string Version { get; init; } = FormatInfo.CurrentVersion;

    /// <summary>Dosyayı üreten yazılım ve zaman.</summary>
    public GeneratorInfo Generator { get; init; } = new();

    /// <summary>Hedef makine ve kontrolcü.</summary>
    public MachineInfo Machine { get; init; } = new();

    /// <summary>Programda kullanılan takımlar. <see cref="ToolChangeEvent"/> bunlara numarayla başvurur.</summary>
    public IReadOnlyList<ToolInfo> Tools { get; init; } = [];

    /// <summary>Sıralı olaylar. Post bunları baştan sona işler.</summary>
    public IReadOnlyList<ProgramEvent> Events { get; init; } = [];
}

public static class FormatInfo
{
    public const string Name = "profilcam.events";
    public const int CurrentMajor = 1;
    public const int CurrentMinor = 1;
    public static string CurrentVersion => $"{CurrentMajor}.{CurrentMinor}";
}

public sealed record GeneratorInfo
{
    public string Name { get; init; } = "ProfilCAM";
    public string Version { get; init; } = "0.0.0";
    /// <summary>Üretim zamanı (UTC). Testlerde sabit tutulabilmesi için isteğe bağlı.</summary>
    public DateTimeOffset? CreatedUtc { get; init; }
}

public sealed record MachineInfo
{
    /// <summary>Makine tanımının kimliği (ör. "garnet-5x").</summary>
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>Kontrolcü ailesi (ör. "fanuc"). Post bunu kendi uyumluluğunu kontrol etmek için kullanabilir.</summary>
    public string Controller { get; init; } = "";
}

public enum ToolKind
{
    EndMill,
    Drill,
    Saw,
}

public sealed record ToolInfo
{
    /// <summary>Magazin/takım numarası (Tn).</summary>
    public int No { get; init; }
    public string Name { get; init; } = "";
    public ToolKind Kind { get; init; }
    public double Diameter { get; init; }
    /// <summary>Takım boyu (mm). Ön konum ve G43 hesabı post/makine tarafındadır; bu değer bilgi içindir.</summary>
    public double Length { get; init; }
    /// <summary>Takım boyu telafi numarası (Hn).</summary>
    public int LengthOffsetNo { get; init; }
}

/// <summary>Bir nokta. Uzayı olayın bağlamı belirler (yüzey düzlemi yerel koordinatları ya da G54).</summary>
public readonly record struct Point3(double X, double Y, double Z);
