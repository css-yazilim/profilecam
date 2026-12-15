namespace ProfilCam.Interchange;

/// <summary>
/// Olay akışındaki tüm kayıtların tabanı. JSON'da <c>"type"</c> alanı olayın türünü verir
/// ve her zaman nesnenin ilk alanıdır.
/// </summary>
public abstract record ProgramEvent
{
    /// <summary>JSON'daki <c>"type"</c> değeri.</summary>
    public abstract string Type { get; }
}

public enum ProgramType
{
    /// <summary>Bar: bir profil boyundan birden çok parça.</summary>
    Bar,
    /// <summary>Tek parça.</summary>
    SinglePart,
    /// <summary>İkiz (TWIN) işleme.</summary>
    Twin,
}

/// <summary>Programın başı. Başlık ve başlangıç bloklarını üretir.</summary>
public sealed record ProgramStartEvent : ProgramEvent
{
    public override string Type => "programStart";
    public string JobNo { get; init; } = "";
    public string JobName { get; init; } = "";
    public string Description { get; init; } = "";
    public ProgramType ProgramType { get; init; }
    /// <summary>Ham profil boyu (mm).</summary>
    public double BarLength { get; init; }
    /// <summary>
    /// Müşteriye/makineye özgü parametreler (Z-güvenli, park konumu, mengene makrosu, pivot uzunluğu...).
    /// CAM bunları hesaplamaz, yalnızca makine tanımından olduğu gibi taşır.
    /// </summary>
    public IReadOnlyDictionary<string, string> Params { get; init; } = new Dictionary<string, string>();
}

/// <summary>Bir profil boyunun (bar) başlangıcı.</summary>
public sealed record BarStartEvent : ProgramEvent
{
    public override string Type => "barStart";
    public int BarIndex { get; init; }
    public string ProfileId { get; init; } = "";
    public string ProfileName { get; init; } = "";
    public double Length { get; init; }
    /// <summary>Profil kesitinin genişliği (makine Y yönü, mm).</summary>
    public double Width { get; init; }
    /// <summary>Profil kesitinin yüksekliği (makine Z yönü, mm).</summary>
    public double Height { get; init; }
}

/// <summary>Bar içindeki bir parçanın başlangıcı.</summary>
public sealed record PartStartEvent : ProgramEvent
{
    public override string Type => "partStart";
    public int PartIndex { get; init; }
    public string PartNo { get; init; } = "";
    public string PartName { get; init; } = "";
    public double Length { get; init; }
    /// <summary>Parçanın bar üzerindeki başlangıç X'i (G54'te, mm).</summary>
    public double StartX { get; init; }
}

public sealed record ToolChangeEvent : ProgramEvent
{
    public override string Type => "toolChange";
    /// <summary><see cref="InterchangeDocument.Tools"/> içindeki takım numarası.</summary>
    public int ToolNo { get; init; }
}

public sealed record ClampPosition(int No, double X);

/// <summary>
/// Mengenelerin konumlandırılması. Yalnızca kullanılan mengeneler listelenir;
/// kullanılmayanların park konumu makine/post parametresidir.
/// </summary>
public sealed record ClampSetupEvent : ProgramEvent
{
    public override string Type => "clampSetup";
    public IReadOnlyList<ClampPosition> Clamps { get; init; } = [];
}

/// <summary>Operatörün profili yüklemesi: park, durdurma, stoperler, mengeneleri kapama.</summary>
public sealed record LoadPartEvent : ProgramEvent
{
    public override string Type => "loadPart";
    public bool StopperLeft { get; init; }
    public bool StopperRight { get; init; }
}

public enum SpindleDirection
{
    Cw,
    Ccw,
}

public sealed record SpindleEvent : ProgramEvent
{
    public override string Type => "spindle";
    public bool On { get; init; }
    public double Rpm { get; init; }
    public SpindleDirection Direction { get; init; } = SpindleDirection.Cw;
}

public enum Face
{
    Top,
    Front,
    Back,
    Bottom,
    /// <summary>Parçanın baş ucu (testere baş kesimi).</summary>
    Head,
    /// <summary>Parçanın son ucu (testere son kesimi).</summary>
    Tail,
}

/// <summary>
/// İşleme yüzeyinin (eğik düzlemin) değişmesi. Fanuc'ta G68.2 / G53.1 / G43'e karşılık gelir.
/// Bu olaydan sonraki hareket olaylarının koordinatları bu düzlemin yerel koordinatlarıdır.
/// Ön konum ve Z-güvenli yüksekliği post tarafından hesaplanır.
/// </summary>
public sealed record SideChangeEvent : ProgramEvent
{
    public override string Type => "sideChange";
    public Face Face { get; init; }
    /// <summary>A ekseni açısı (derece). Fanuc G68.2'de I.</summary>
    public double A { get; init; }
    /// <summary>C ekseni açısı (derece). Fanuc G68.2'de K.</summary>
    public double C { get; init; }
    /// <summary>Düzlem orijini, G54 koordinatlarında.</summary>
    public Point3 Origin { get; init; }
    /// <summary>Etkin takımın boy telafi numarası (Hn).</summary>
    public int LengthOffsetNo { get; init; }
}

/// <summary>Bir işlemin (delik, kanal, kesim...) başlangıcı. Yalnızca bilgi ve yorum içindir.</summary>
public sealed record OperationStartEvent : ProgramEvent
{
    public override string Type => "operationStart";
    public string OperationId { get; init; } = "";
    public string Kind { get; init; } = "";
    public string Name { get; init; } = "";
}

public sealed record OperationEndEvent : ProgramEvent
{
    public override string Type => "operationEnd";
    public string OperationId { get; init; } = "";
}

public sealed record CoolantEvent : ProgramEvent
{
    public override string Type => "coolant";
    public bool On { get; init; }
}

/// <summary>Hızlı hareket (G00), yerel mutlak koordinatlarda.</summary>
public sealed record RapidEvent : ProgramEvent
{
    public override string Type => "rapid";
    public Point3 To { get; init; }
}

/// <summary>Doğrusal ilerleme (G01), yerel mutlak koordinatlarda.</summary>
public sealed record FeedEvent : ProgramEvent
{
    public override string Type => "feed";
    public Point3 To { get; init; }
    /// <summary>İlerleme (mm/dak).</summary>
    public double Feed { get; init; }
}

/// <summary>Yerel XY düzleminde yay (G02/G03). 180°'den büyük yay gönderilmez.</summary>
public sealed record ArcEvent : ProgramEvent
{
    public override string Type => "arc";
    public Point3 To { get; init; }
    /// <summary>Yay merkezi, yerel mutlak koordinatlarda.</summary>
    public Point3 Center { get; init; }
    public double Radius { get; init; }
    /// <summary>true: saat yönü (G02), false: saat yönü tersi (G03).</summary>
    public bool Clockwise { get; init; }
    public double Feed { get; init; }
}

/// <summary>
/// Yatay testere kesimi. Testere yerel Y'de <see cref="PlungeY"/>'ye dalar, yerel X'te
/// <see cref="CutLength"/> kadar keser ve <see cref="ApproachY"/>'ye geri çekilir.
/// Koordinatlar bir önceki <see cref="SideChangeEvent"/> düzleminde yereldir.
/// </summary>
public sealed record SawCutEvent : ProgramEvent
{
    public override string Type => "sawCut";
    public Face End { get; init; }
    /// <summary>Kesimin G54'teki X konumu (bilgi için).</summary>
    public double CutX { get; init; }
    public double ApproachY { get; init; }
    public double PlungeY { get; init; }
    /// <summary>Kesim boyu, yerel X yönünde işaretli (ör. -60).</summary>
    public double CutLength { get; init; }
    public double PlungeFeed { get; init; }
    public double CutFeed { get; init; }
    public double RetractFeed { get; init; }
}

public sealed record PartEndEvent : ProgramEvent
{
    public override string Type => "partEnd";
    public int PartIndex { get; init; }
}

public sealed record BarEndEvent : ProgramEvent
{
    public override string Type => "barEnd";
    public int BarIndex { get; init; }
}

/// <summary>Programın sonu: iş mili durur, makine park eder, program biter.</summary>
public sealed record ProgramEndEvent : ProgramEvent
{
    public override string Type => "programEnd";
}

/// <summary>
/// Okuyucunun tanımadığı olay (daha yeni bir alt sürümden). Ham JSON'u ile korunur;
/// post bunu yok sayabilir ya da uyarı verebilir.
/// </summary>
public sealed record UnknownEvent : ProgramEvent
{
    private readonly string _type;
    public UnknownEvent(string type, string rawJson)
    {
        _type = type;
        RawJson = rawJson;
    }
    public override string Type => _type;
    public string RawJson { get; }
}
