using System.Text.Json.Serialization;
using ProfilCam.Interchange;

namespace ProfilCam.Core.Model;

/// <summary>
/// Parça üzerindeki bir işlem. Konumlar yüzeyin yerel koordinatlarındadır:
/// X parça başından itibaren profil boyunca, Y yüzey düzleminin yerel Y'si, derinlik yüzeyden içeri.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(HoleOperation), "hole")]
[JsonDerivedType(typeof(SlotOperation), "slot")]
[JsonDerivedType(typeof(SawCutOperation), "sawCut")]
public abstract record Operation
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public int ToolNo { get; init; }
    /// <summary>İş mili devri (dev/dak).</summary>
    public double Rpm { get; init; }

    /// <summary>İşlemin yapıldığı yüzey.</summary>
    [JsonIgnore]
    public abstract Face Face { get; }

    [JsonIgnore]
    public abstract string KindName { get; }
}

/// <summary>Dairesel delik: takım çapına eşitse dalarak, büyükse dairesel interpolasyonla.</summary>
public sealed record HoleOperation : Operation
{
    public Face Side { get; init; } = Face.Top;
    public double X { get; init; }
    public double Y { get; init; }
    public double Diameter { get; init; }
    public double Depth { get; init; }
    /// <summary>Yüzeyin üstünde yaklaşma yüksekliği (yerel Z, mm).</summary>
    public double ApproachZ { get; init; } = 10;
    public double PlungeFeed { get; init; } = 400;
    public double Feed { get; init; } = 800;

    public override Face Face => Side;
    public override string KindName => "hole";
}

/// <summary>Düz kanal: (X1,Y1)'den (X2,Y2)'ye takım çapında.</summary>
public sealed record SlotOperation : Operation
{
    public Face Side { get; init; } = Face.Top;
    public double X1 { get; init; }
    public double Y1 { get; init; }
    public double X2 { get; init; }
    public double Y2 { get; init; }
    public double Depth { get; init; }
    public double ApproachZ { get; init; } = 10;
    public double PlungeFeed { get; init; } = 400;
    public double Feed { get; init; } = 800;

    public override Face Face => Side;
    public override string KindName => "slot";
}

public enum CutEnd
{
    Head,
    Tail,
}

/// <summary>Testere ile yatay ebatlama kesimi (baş ya da son). Faz 1'de 90°.</summary>
public sealed record SawCutOperation : Operation
{
    public CutEnd End { get; init; }
    /// <summary>Profilin altından taşma (mm). Düzlem orijini Z = -Overcut olur.</summary>
    public double Overcut { get; init; } = 3;
    /// <summary>Profil üstünden yaklaşma boşluğu (mm).</summary>
    public double Clearance { get; init; } = 10;
    public double PlungeFeed { get; init; } = 200;
    public double CutFeed { get; init; } = 200;
    public double RetractFeed { get; init; } = 600;

    public override Face Face => End == CutEnd.Head ? Face.Head : Face.Tail;
    public override string KindName => "sawCut";
}
