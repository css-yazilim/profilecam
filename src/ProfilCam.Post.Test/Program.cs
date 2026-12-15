using ProfilCam.Interchange;
using ProfilCam.Post.Test;

// Kullanım: profilcam-post-test <girdi.pcev.json> [-o <çıktı.nc>]
// Çıkış kodları: 0 başarılı, 1 kullanım hatası, 2 ara format okunamadı, 3 post hatası.

if (args.Length == 0 || args.Contains("-h") || args.Contains("--help"))
{
    Console.Error.WriteLine("Kullanım: profilcam-post-test <girdi.pcev.json> [-o <çıktı.nc>]");
    Console.Error.WriteLine($"Ara format sürümü: {FormatInfo.CurrentVersion} ({FormatInfo.Name})");
    return args.Length == 0 ? 1 : 0;
}

var input = args[0];
string? output = null;
for (var i = 1; i < args.Length; i++)
{
    if (args[i] is "-o" or "--output" && i + 1 < args.Length) output = args[++i];
    else
    {
        Console.Error.WriteLine($"Bilinmeyen argüman: {args[i]}");
        return 1;
    }
}

InterchangeDocument doc;
try
{
    doc = EventStreamSerializer.Read(input);
}
catch (Exception ex) when (ex is InterchangeFormatException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"HATA: {ex.Message}");
    return 2;
}

var post = new FanucTestPost();
string nc;
try
{
    nc = post.Run(doc);
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"POST HATASI: {ex.Message}");
    return 3;
}

foreach (var w in post.Warnings) Console.Error.WriteLine($"UYARI: {w}");

if (output is null) Console.Out.Write(nc);
else File.WriteAllText(output, nc);
return 0;
