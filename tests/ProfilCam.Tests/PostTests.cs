using ProfilCam.Core.Generation;
using ProfilCam.Core.Samples;
using ProfilCam.Interchange;
using ProfilCam.Post.Test;

namespace ProfilCam.Tests;

public class PostTests
{
    private static (string Nc, FanucTestPost Post) Run(InterchangeDocument? doc = null)
    {
        doc ??= ProgramGenerator.Generate(SampleProjects.OrnekGarnet(), GeneratorTests.Fixed);
        var post = new FanucTestPost();
        return (post.Run(doc), post);
    }

    private static string[] Blocks(string nc) =>
        nc.Split('\n', StringSplitOptions.RemoveEmptyEntries)
          .Select(l => l.StartsWith('N') ? l[(l.IndexOf(' ') + 1)..].Trim() : l)
          .ToArray();

    [Theory]
    // ornek_garnet.nc'deki satırlar (yorumlar hariç)
    [InlineData("G68.2 P1 X5 Y0 Z60 I-90 J0 K-180")]
    [InlineData("G68.2 P1 X5 Y0 Z60 I0 J0 K0")]
    [InlineData("G68.2 P1 X5 Y60 Z60 I90 J0 K-180")]
    [InlineData("G68.2 P1 X5 Y0 Z-3 I90 J0 K90")]
    [InlineData("G68.2 P1 X1005 Y60 Z-3 I90 J0 K-90")]
    [InlineData("M111 M112 M113")]
    [InlineData("M117 M118")]
    [InlineData("M101 M102 M103")]
    [InlineData("#101=60.000")]
    [InlineData("#108=7890.000")]
    [InlineData("G65 P9003")]
    [InlineData("#14=0")]
    [InlineData("G00 X2200 Y200 A0")]
    [InlineData("M21 M23")]
    [InlineData("S6000 M3")]
    [InlineData("S4000 M3")]
    [InlineData("G00 Z320.5")]
    [InlineData("G00 Z380.25")]
    [InlineData("G43 H4")]
    [InlineData("G43 H6")]
    [InlineData("G00 X0 Y173 Z0")]
    [InlineData("G01 Y100 F200")]
    [InlineData("G01 X-60")]
    [InlineData("G01 Y173 F600")]
    [InlineData("M30")]
    public void Ornek_gcode_bloklari_uretilir(string block) =>
        Assert.Contains(block, Blocks(Run().Nc));

    [Fact]
    public void Program_basi_ve_sonu()
    {
        var nc = Run().Nc;
        Assert.StartsWith("%\nO0001\n", nc);
        Assert.EndsWith("M30\n%\n", nc);
    }

    [Fact]
    public void Bilinmeyen_olay_uyari_verir()
    {
        var doc = ProgramGenerator.Generate(SampleProjects.OrnekGarnet(), GeneratorTests.Fixed);
        var events = doc.Events.ToList();
        events.Insert(1, new UnknownEvent("laserMark", """{"type":"laserMark"}"""));
        var (_, post) = Run(doc with { Events = events });
        Assert.Contains(post.Warnings, w => w.Contains("laserMark"));
    }

    [Fact]
    public void Ornek_test_post_cikisi_altin_dosya() =>
        Golden.Check("ornek_garnet.test-post.nc", Run().Nc);
}
