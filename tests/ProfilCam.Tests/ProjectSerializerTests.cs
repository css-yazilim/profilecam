using ProfilCam.Core.Model;
using ProfilCam.Core.Samples;
using ProfilCam.Core.Serialization;

namespace ProfilCam.Tests;

public class ProjectSerializerTests
{
    [Fact]
    public void Gidis_donus()
    {
        var json = ProjectSerializer.Serialize(SampleProjects.OrnekGarnet());
        var back = ProjectSerializer.Deserialize(json);
        Assert.Equal(json, ProjectSerializer.Serialize(back));
        var ops = back.Job.Bars[0].Parts[0].Operations;
        Assert.IsType<HoleOperation>(ops[0]);
        Assert.IsType<SawCutOperation>(ops[4]);
    }

    [Fact]
    public void Ornek_proje_dosyasi_okunur_ve_gecerli()
    {
        var p = ProjectSerializer.Load(Path.Combine(AppContext.BaseDirectory, "samples", "ornek_garnet.pcam.json"));
        Assert.Empty(ProjectValidator.Validate(p));
    }

    [Fact]
    public void Ornek_proje_altin_dosya() =>
        Golden.Check("ornek_garnet.pcam.json", ProjectSerializer.Serialize(SampleProjects.OrnekGarnet()));

    [Fact]
    public void Yanlis_surum_reddedilir() =>
        Assert.Throws<ProjectFormatException>(() =>
            ProjectSerializer.Deserialize("""{"format":"profilcam.project","version":"2.0","project":{}}"""));
}
