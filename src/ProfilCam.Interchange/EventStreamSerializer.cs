using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace ProfilCam.Interchange;

/// <summary>Ara format dosyası okunamadığında atılır.</summary>
public sealed class InterchangeFormatException(string message) : Exception(message);

/// <summary>Ara formatı (olay akışı JSON) okur ve yazar.</summary>
public static class EventStreamSerializer
{
    private static readonly Dictionary<string, Type> EventTypes = new()
    {
        ["programStart"] = typeof(ProgramStartEvent),
        ["barStart"] = typeof(BarStartEvent),
        ["partStart"] = typeof(PartStartEvent),
        ["toolChange"] = typeof(ToolChangeEvent),
        ["clampSetup"] = typeof(ClampSetupEvent),
        ["loadPart"] = typeof(LoadPartEvent),
        ["spindle"] = typeof(SpindleEvent),
        ["sideChange"] = typeof(SideChangeEvent),
        ["operationStart"] = typeof(OperationStartEvent),
        ["operationEnd"] = typeof(OperationEndEvent),
        ["coolant"] = typeof(CoolantEvent),
        ["rapid"] = typeof(RapidEvent),
        ["feed"] = typeof(FeedEvent),
        ["arc"] = typeof(ArcEvent),
        ["sawCut"] = typeof(SawCutEvent),
        ["partEnd"] = typeof(PartEndEvent),
        ["barEnd"] = typeof(BarEndEvent),
        ["programEnd"] = typeof(ProgramEndEvent),
    };

    /// <summary>Bu sürümün tanıdığı olay türleri.</summary>
    public static IReadOnlyCollection<string> KnownEventTypes => EventTypes.Keys;

    public static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var o = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            NumberHandling = JsonNumberHandling.Strict,
        };
        o.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        o.Converters.Add(new ProgramEventConverter());
        return o;
    }

    public static string Serialize(InterchangeDocument doc) => JsonSerializer.Serialize(doc, Options);

    public static void Write(InterchangeDocument doc, Stream stream) => JsonSerializer.Serialize(stream, doc, Options);

    public static InterchangeDocument Deserialize(string json)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new InterchangeFormatException($"Geçersiz JSON: {ex.Message}");
        }
        if (root is not JsonObject obj)
            throw new InterchangeFormatException("Kök bir JSON nesnesi olmalı.");

        var format = obj["format"]?.GetValue<string>();
        if (format != FormatInfo.Name)
            throw new InterchangeFormatException($"Bilinmeyen biçim '{format}'. Beklenen: '{FormatInfo.Name}'.");

        CheckVersion(obj["version"]?.GetValue<string>());

        try
        {
            return JsonSerializer.Deserialize<InterchangeDocument>(json, Options)
                   ?? throw new InterchangeFormatException("Boş belge.");
        }
        catch (JsonException ex)
        {
            throw new InterchangeFormatException($"Ara format okunamadı ({ex.Path}): {ex.Message}");
        }
    }

    public static InterchangeDocument Read(string path) => Deserialize(File.ReadAllText(path));

    /// <summary>Ana sürüm aynı olmalı. Daha yeni alt sürüm kabul edilir (bilinmeyen olaylar <see cref="UnknownEvent"/> olur).</summary>
    public static void CheckVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            throw new InterchangeFormatException("'version' alanı yok.");
        var parts = version.Split('.');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var major) || !int.TryParse(parts[1], out _))
            throw new InterchangeFormatException($"Geçersiz sürüm '{version}'. Beklenen biçim: ana.alt");
        if (major != FormatInfo.CurrentMajor)
            throw new InterchangeFormatException(
                $"Ara format sürümü {version} desteklenmiyor. Bu okuyucu {FormatInfo.CurrentMajor}.x sürümlerini okur.");
    }

    private sealed class ProgramEventConverter : JsonConverter<ProgramEvent>
    {
        public override ProgramEvent Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var doc = JsonDocument.ParseValue(ref reader);
            var el = doc.RootElement;
            if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty("type", out var typeEl) ||
                typeEl.ValueKind != JsonValueKind.String)
                throw new JsonException("Olayın 'type' alanı yok.");

            var type = typeEl.GetString()!;
            if (!EventTypes.TryGetValue(type, out var clr))
                return new UnknownEvent(type, el.GetRawText());

            return (ProgramEvent)(el.Deserialize(clr, options)
                                  ?? throw new JsonException($"'{type}' olayı okunamadı."));
        }

        public override void Write(Utf8JsonWriter writer, ProgramEvent value, JsonSerializerOptions options)
        {
            if (value is UnknownEvent unknown)
            {
                using var raw = JsonDocument.Parse(unknown.RawJson);
                raw.RootElement.WriteTo(writer);
                return;
            }

            // "type" ilk alan olsun; diğer dillerde yazılan postlar akış halinde okuyabilsin.
            var node = JsonSerializer.SerializeToNode(value, value.GetType(), options)!.AsObject();
            node.Remove("type");
            writer.WriteStartObject();
            writer.WriteString("type", value.Type);
            foreach (var (key, val) in node)
            {
                writer.WritePropertyName(key);
                if (val is null) writer.WriteNullValue();
                else val.WriteTo(writer, options);
            }
            writer.WriteEndObject();
        }
    }
}
