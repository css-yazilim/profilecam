namespace ProfilCam.Core.Model;

/// <summary>
/// Proje dosyasının içeriği: makine, profiller ve iş. Sürümlü JSON olarak saklanır
/// (bkz. <see cref="Serialization.ProjectSerializer"/>).
/// </summary>
public sealed record Project
{
    public MachineDefinition Machine { get; init; } = new();
    public IReadOnlyList<Profile> Profiles { get; init; } = [];
    public Job Job { get; init; } = new();

    public Profile? FindProfile(string id) => Profiles.FirstOrDefault(p => p.Id == id);
}
