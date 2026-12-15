namespace ProfilCam.Tests;

/// <summary>
/// Altın dosya karşılaştırması. PROFILCAM_UPDATE_GOLDEN=1 ile çalıştırılırsa depodaki samples/
/// dosyaları yeniden yazılır.
/// </summary>
internal static class Golden
{
    public static void Check(string fileName, string actual)
    {
        actual = actual.Replace("\r\n", "\n");
        if (Environment.GetEnvironmentVariable("PROFILCAM_UPDATE_GOLDEN") == "1")
        {
            File.WriteAllText(Path.Combine(RepoRoot(), "samples", fileName), actual);
            return;
        }
        var path = Path.Combine(AppContext.BaseDirectory, "samples", fileName);
        Assert.True(File.Exists(path), $"{fileName} yok. PROFILCAM_UPDATE_GOLDEN=1 ile oluşturun.");
        var expected = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(expected, actual);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ProfilCam.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Depo kökü bulunamadı.");
    }
}
