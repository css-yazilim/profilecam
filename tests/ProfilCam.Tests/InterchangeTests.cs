using System.Text.Json.Nodes;
using ProfilCam.Core.Generation;
using ProfilCam.Core.Samples;
using ProfilCam.Interchange;

namespace ProfilCam.Tests;

public class InterchangeTests
{
    private static string SampleJson() =>
        EventStreamSerializer.Serialize(ProgramGenerator.Generate(SampleProjects.OrnekGarnet(), GeneratorTests.Fixed));

    [Fact]
    public void Gidis_donus_ayni_json()
    {
        var json = SampleJson();
        var back = EventStreamSerializer.Deserialize(json);
        Assert.Equal(json, EventStreamSerializer.Serialize(back));
        Assert.IsType<ProgramStartEvent>(back.Events[0]);
        Assert.DoesNotContain(back.Events, e => e is UnknownEvent);
    }

    [Fact]
    public void Type_her_olayin_ilk_alani()
    {
        var events = JsonNode.Parse(SampleJson())!["events"]!.AsArray();
        Assert.All(events, e => Assert.Equal("type", e!.AsObject().First().Key));
    }

    [Fact]
    public void Kok_alanlar()
    {
        var root = JsonNode.Parse(SampleJson())!.AsObject();
        Assert.Equal(FormatInfo.Name, (string?)root["format"]);
        Assert.Equal("1.1", (string?)root["version"]);
        Assert.Equal("fanuc", (string?)root["machine"]!["controller"]);
    }

    [Theory]
    [InlineData("2.0")]
    [InlineData("0.9")]
    [InlineData("1")]
    [InlineData("abc")]
    public void Farkli_ana_surum_reddedilir(string version)
    {
        var root = JsonNode.Parse(SampleJson())!.AsObject();
        root["version"] = version;
        Assert.Throws<InterchangeFormatException>(() => EventStreamSerializer.Deserialize(root.ToJsonString()));
    }

    [Fact]
    public void Yanlis_bicim_reddedilir()
    {
        var root = JsonNode.Parse(SampleJson())!.AsObject();
        root["format"] = "baska.bir.sey";
        Assert.Throws<InterchangeFormatException>(() => EventStreamSerializer.Deserialize(root.ToJsonString()));
        Assert.Throws<InterchangeFormatException>(() => EventStreamSerializer.Deserialize("[1,2"));
    }

    [Fact]
    public void Yeni_alt_surumdeki_bilinmeyen_olay_korunur()
    {
        var root = JsonNode.Parse(SampleJson())!.AsObject();
        root["version"] = "1.9";
        var events = root["events"]!.AsArray();
        events.Insert(1, new JsonObject { ["type"] = "laserMark", ["text"] = "ABC" });
        // Bilinen bir olaya yeni alan eklemek de sorun olmamalı.
        events[0]!.AsObject()["futureField"] = 42;

        var doc = EventStreamSerializer.Deserialize(root.ToJsonString());
        var unknown = Assert.IsType<UnknownEvent>(doc.Events[1]);
        Assert.Equal("laserMark", unknown.Type);

        // Yeniden yazınca ham hali korunur.
        var again = JsonNode.Parse(EventStreamSerializer.Serialize(doc))!["events"]![1]!;
        Assert.Equal("ABC", (string?)again["text"]);
    }
}
