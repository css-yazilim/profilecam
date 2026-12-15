using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ProfilCam.Core.Model;

namespace ProfilCam.Core.Serialization;

public sealed class ProjectFormatException(string message) : Exception(message);

/// <summary>
/// Proje dosyasını (<c>.pcam.json</c>) okur/yazar. Kök: <c>{"format":"profilcam.project","version":"1.0","project":{...}}</c>.
/// </summary>
public static class ProjectSerializer
{
    public const string FormatName = "profilcam.project";
    public const int CurrentMajor = 1;
    public const int CurrentMinor = 0;

    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var o = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DictionaryKeyPolicy = null,
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        o.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        return o;
    }

    private sealed record Envelope(string Format, string Version, Project Project);

    public static string Serialize(Project project) =>
        JsonSerializer.Serialize(new Envelope(FormatName, $"{CurrentMajor}.{CurrentMinor}", project), Options);

    public static Project Deserialize(string json)
    {
        JsonObject root;
        try
        {
            root = JsonNode.Parse(json) as JsonObject ?? throw new ProjectFormatException("Kök bir JSON nesnesi olmalı.");
        }
        catch (JsonException ex)
        {
            throw new ProjectFormatException($"Geçersiz JSON: {ex.Message}");
        }

        if (root["format"]?.GetValue<string>() != FormatName)
            throw new ProjectFormatException($"Bu bir ProfilCAM proje dosyası değil (format ≠ '{FormatName}').");
        var version = root["version"]?.GetValue<string>() ?? "";
        if (!version.StartsWith($"{CurrentMajor}.", StringComparison.Ordinal))
            throw new ProjectFormatException($"Proje sürümü '{version}' desteklenmiyor. Bu sürüm {CurrentMajor}.x okur.");

        try
        {
            return JsonSerializer.Deserialize<Envelope>(json, Options)?.Project
                   ?? throw new ProjectFormatException("Projede 'project' alanı yok.");
        }
        catch (JsonException ex)
        {
            throw new ProjectFormatException($"Proje okunamadı ({ex.Path}): {ex.Message}");
        }
    }

    public static Project Load(string path) => Deserialize(File.ReadAllText(path));

    public static void Save(Project project, string path) => File.WriteAllText(path, Serialize(project));
}
