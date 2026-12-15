using System.Globalization;
using System.Text;
using ProfilCam.Interchange;

namespace ProfilCam.Post.Test;

/// <summary>
/// Ara formatı okuyan basit Fanuc test postu. Amacı formatın uçtan uca çalıştığını göstermek ve
/// Özer'in yazacağı gerçek posta örnek olmaktır; makineye gönderilecek kod üretmez.
/// Müşteriye özgü değerler (Z-güvenli, park, mengene makrosu, M-kodları) programStart.params'tan okunur.
/// Ön konumun X/Y'si (pivot ve takım boyu hesabı) bu postta yapılmaz; yalnızca A/C yazılır.
/// </summary>
public sealed class FanucTestPost
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private readonly StringBuilder _out = new();
    private readonly List<string> _warnings = [];
    private Dictionary<int, ToolInfo> _tools = [];
    private IReadOnlyDictionary<string, string> _params = new Dictionary<string, string>();
    private int _lineNo;
    private int _lineStep = 10;

    // Modal durum
    private ToolInfo? _tool;
    private bool _planeActive;
    private bool _spindleOn;
    private double? _x, _y, _z, _f;
    private IReadOnlyList<ClampPosition> _clamps = [];

    public IReadOnlyList<string> Warnings => _warnings;

    public string Run(InterchangeDocument doc)
    {
        if (!string.Equals(doc.Machine.Controller, "fanuc", StringComparison.OrdinalIgnoreCase))
            _warnings.Add($"Bu post Fanuc için; makine kontrolcüsü '{doc.Machine.Controller}'.");

        _tools = doc.Tools.ToDictionary(t => t.No);
        foreach (var ev in doc.Events)
        {
            switch (ev)
            {
                case ProgramStartEvent e: ProgramStart(e); break;
                case BarStartEvent e: Line($"(BAR {e.BarIndex + 1}: {Text(e.ProfileName)} L={Num(e.Length)} {Num(e.Width)}x{Num(e.Height)})"); break;
                case PartStartEvent e: Line($"(PARCA {Text(e.PartNo)} {Text(e.PartName)} L={Num(e.Length)} X={Num(e.StartX)})"); break;
                case ToolChangeEvent e: ToolChange(e); break;
                case ClampSetupEvent e: ClampSetup(e); break;
                case LoadPartEvent e: LoadPart(e); break;
                case SpindleEvent e: Spindle(e); break;
                case SideChangeEvent e: SideChange(e); break;
                case OperationStartEvent e: Line($"( {Text(e.Name)} [{Text(e.OperationId)}] )"); break;
                case OperationEndEvent: break;
                case CoolantEvent e: Line(e.On ? "M8" : "M9"); break;
                case RapidEvent e: Move("G00", e.To, null); break;
                case FeedEvent e: Move("G01", e.To, e.Feed); break;
                case ArcEvent e: Arc(e); break;
                case SawCutEvent e: SawCut(e); break;
                case PartEndEvent: break;
                case BarEndEvent: break;
                case ProgramEndEvent: ProgramEnd(); break;
                case UnknownEvent e: _warnings.Add($"Tanınmayan olay '{e.Type}' atlandı."); break;
                default: _warnings.Add($"İşlenmeyen olay '{ev.Type}'."); break;
            }
        }
        return _out.ToString();
    }

    private void ProgramStart(ProgramStartEvent e)
    {
        _params = e.Params;
        _lineNo = (int)Param("nc.lineStart", 10) - _lineStep;
        _lineStep = (int)Param("nc.lineStep", 10);

        Raw("%");
        Raw($"O{ParamText("program.no", "0001")}");
        Raw("(PROFILCAM TEST POST - MAKINEYE GONDERMEYIN)");
        Raw($"(IS NO    : {Text(e.JobNo)})");
        Raw($"(IS ADI   : {Text(e.JobName)})");
        Raw($"(ACIKLAMA : {Text(e.Description)})");
        Raw($"(PROGTYPE : {e.ProgramType} L={Num(e.BarLength)})");
        if (_params.TryGetValue("pivotLength", out var pivot)) Raw($"(PIVOT    : {pivot})");
        Line("G90 G59 G49");
        Line("G54 G91 G28 Z0");
        Line("G90 G54");
    }

    private void ToolChange(ToolChangeEvent e)
    {
        if (!_tools.TryGetValue(e.ToolNo, out var tool))
            throw new InvalidOperationException($"T{e.ToolNo} takım listesinde yok.");
        PlaneOff(retract: false);
        if (_spindleOn) Spindle(new SpindleEvent { On = false });
        Line("G90 G59 G49");
        Line("G54 G91 G28 Z0");
        Line("G90 G59");
        Line($"T{tool.No} M6 ({Text(tool.Name)})");
        Line("G90");
        _tool = tool;
    }

    private void ClampSetup(ClampSetupEvent e)
    {
        _clamps = e.Clamps;
        if (e.Clamps.Count == 0) return;
        Line($"(MENGENE {string.Join(" ", e.Clamps.Select(c => c.No))})");
        var openBase = (int)Param("clamp.openMBase", 110);
        MCodes(e.Clamps.Select(c => openBase + c.No));
        var firstVar = (int)Param("clamp.firstVar", 101);
        foreach (var c in e.Clamps)
            Line($"#{firstVar + c.No - 1}={c.X.ToString("0.000", Inv)}");
        Line($"G65 P{ParamText("clamp.macro", "9003")}");
        foreach (var v in ParamText("clamp.resetVars", "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            Line($"#{v}=0");
    }

    private void LoadPart(LoadPartEvent e)
    {
        Park();
        Line("M00");
        var stoppers = new List<string>();
        if (e.StopperLeft) stoppers.Add(ParamText("stopper.left", "M21"));
        if (e.StopperRight) stoppers.Add(ParamText("stopper.right", "M23"));
        if (stoppers.Count > 0) Line(string.Join(" ", stoppers));
        var closeBase = (int)Param("clamp.closeMBase", 100);
        MCodes(_clamps.Select(c => closeBase + c.No));
    }

    private void Spindle(SpindleEvent e)
    {
        if (e.On)
        {
            Line($"S{Num(e.Rpm)} {(e.Direction == SpindleDirection.Cw ? "M3" : "M4")}");
            _spindleOn = true;
        }
        else if (_spindleOn)
        {
            Line("M05");
            _spindleOn = false;
        }
    }

    private void SideChange(SideChangeEvent e)
    {
        PlaneOff(retract: true);
        Line($"( YUZEY {e.Face.ToString().ToUpperInvariant()} A{Num(e.A)} C{Num(e.C)} )");
        Line("G90 G54");
        Line($"G00 A{Num(e.A)} C{Num(e.C)} (ON KONUM XY POSTTA HESAPLANMADI)");
        Line($"G68.2 P1 X{Num(e.Origin.X)} Y{Num(e.Origin.Y)} Z{Num(e.Origin.Z)} I{Num(e.A)} J0 K{Num(e.C)}");
        Line("G53.1");
        Line($"G43 H{e.LengthOffsetNo}");
        _planeActive = true;
        _x = _y = _z = null;
        _f = null;
    }

    private void Move(string g, Point3 p, double? feed)
    {
        var sb = new StringBuilder(g);
        Axis(sb, 'X', p.X, ref _x);
        Axis(sb, 'Y', p.Y, ref _y);
        Axis(sb, 'Z', p.Z, ref _z);
        if (feed is { } f && f != _f)
        {
            sb.Append(" F").Append(Num(f));
            _f = f;
        }
        if (sb.Length > g.Length) Line(sb.ToString());
    }

    private void Arc(ArcEvent e)
    {
        var sb = new StringBuilder(e.Clockwise ? "G02" : "G03");
        sb.Append(" X").Append(Num(e.To.X)).Append(" Y").Append(Num(e.To.Y));
        if (e.To.Z != _z) sb.Append(" Z").Append(Num(e.To.Z));
        sb.Append(" R").Append(Num(e.Radius));
        if (e.Feed != _f)
        {
            sb.Append(" F").Append(Num(e.Feed));
            _f = e.Feed;
        }
        (_x, _y, _z) = (e.To.X, e.To.Y, e.To.Z);
        Line(sb.ToString());
    }

    private void SawCut(SawCutEvent e)
    {
        Line("( TESTERE KESIM )");
        Line($"G00 X0 Y{Num(e.ApproachY)} Z0");
        Line($"G01 Y{Num(e.PlungeY)} F{Num(e.PlungeFeed)}");
        Line(e.CutFeed == e.PlungeFeed ? $"G01 X{Num(e.CutLength)}" : $"G01 X{Num(e.CutLength)} F{Num(e.CutFeed)}");
        Line($"G01 Y{Num(e.ApproachY)} F{Num(e.RetractFeed)}");
        (_x, _y, _z, _f) = (e.CutLength, e.ApproachY, 0, e.RetractFeed);
    }

    private void ProgramEnd()
    {
        PlaneOff(retract: true);
        if (_spindleOn) Spindle(new SpindleEvent { On = false });
        Park();
        Line("M30");
        Raw("%");
    }

    private void PlaneOff(bool retract)
    {
        if (!_planeActive) return;
        Line("G69");
        Line("G49");
        Line("G90");
        if (retract)
        {
            var key = _tool?.Kind == ToolKind.Saw ? "safeZ.saw" : "safeZ.mill";
            Line($"G00 Z{ParamText(key, "300")}");
        }
        _planeActive = false;
    }

    private void Park()
    {
        Line("G90 G59 G49");
        Line("G00 G91 G28 Z0");
        Line("G54 G90");
        Line($"G00 X{ParamText("park.x", "0")} Y{ParamText("park.y", "0")} A{ParamText("park.a", "0")}");
    }

    private void MCodes(IEnumerable<int> codes)
    {
        foreach (var chunk in codes.Chunk(3)) // Fanuc: satırda en fazla 3 M-kodu
            Line(string.Join(" ", chunk.Select(m => $"M{m}")));
    }

    private static void Axis(StringBuilder sb, char axis, double v, ref double? last)
    {
        if (last is { } l && Math.Abs(l - v) < 1e-9) return;
        sb.Append(' ').Append(axis).Append(Num(v));
        last = v;
    }

    private double Param(string key, double fallback) =>
        _params.TryGetValue(key, out var s) && double.TryParse(s, NumberStyles.Float, Inv, out var v) ? v : fallback;

    private string ParamText(string key, string fallback) =>
        _params.TryGetValue(key, out var s) && !string.IsNullOrWhiteSpace(s) ? s : fallback;

    internal static string Num(double v)
    {
        var s = Math.Round(v, 3).ToString("0.###", Inv);
        return s == "-0" ? "0" : s;
    }

    /// <summary>Fanuc yorumunda parantez ve Türkçe karakter kullanılmaz.</summary>
    private static string Text(string s)
    {
        var map = new Dictionary<char, char> { ['ç'] = 'c', ['Ç'] = 'C', ['ğ'] = 'g', ['Ğ'] = 'G', ['ı'] = 'i', ['İ'] = 'I', ['ö'] = 'o', ['Ö'] = 'O', ['ş'] = 's', ['Ş'] = 'S', ['ü'] = 'u', ['Ü'] = 'U', ['('] = '[', [')'] = ']' };
        var sb = new StringBuilder(s.Length);
        foreach (var c in s) sb.Append(map.TryGetValue(c, out var r) ? r : c);
        return sb.ToString().ToUpperInvariant();
    }

    private void Raw(string s) => _out.Append(s).Append('\n');

    private void Line(string s)
    {
        _lineNo += _lineStep;
        _out.Append('N').Append(_lineNo.ToString(Inv).PadRight(6)).Append(s).Append('\n');
    }
}
