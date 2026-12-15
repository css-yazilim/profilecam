using ProfilCam.Core.Model;
using ProfilCam.Interchange;

namespace ProfilCam.Core.Generation;

/// <summary>İşlemlerin yüzey düzlemindeki (yerel) takım yolları.</summary>
internal static class Toolpaths
{
    private const double Eps = 1e-6;

    /// <summary>
    /// Delik: merkeze yaklaş, dal; delik takımdan büyükse yarıçapa çık, iki yarım daire (G02),
    /// merkeze dön, geri çekil.
    /// </summary>
    public static void Hole(List<ProgramEvent> e, HoleOperation h, Tool tool)
    {
        var z = -h.Depth;
        e.Add(new RapidEvent { To = new Point3(h.X, h.Y, h.ApproachZ) });
        e.Add(new FeedEvent { To = new Point3(h.X, h.Y, z), Feed = h.PlungeFeed });

        var r = (h.Diameter - tool.Diameter) / 2;
        if (r > Eps)
        {
            var center = new Point3(h.X, h.Y, z);
            var right = new Point3(h.X + r, h.Y, z);
            var left = new Point3(h.X - r, h.Y, z);
            e.Add(new FeedEvent { To = right, Feed = h.Feed });
            e.Add(new ArcEvent { To = left, Center = center, Radius = r, Clockwise = true, Feed = h.Feed });
            e.Add(new ArcEvent { To = right, Center = center, Radius = r, Clockwise = true, Feed = h.Feed });
            e.Add(new FeedEvent { To = center, Feed = h.Feed });
        }

        e.Add(new RapidEvent { To = new Point3(h.X, h.Y, h.ApproachZ) });
    }

    public static void Slot(List<ProgramEvent> e, SlotOperation s)
    {
        var z = -s.Depth;
        e.Add(new RapidEvent { To = new Point3(s.X1, s.Y1, s.ApproachZ) });
        e.Add(new FeedEvent { To = new Point3(s.X1, s.Y1, z), Feed = s.PlungeFeed });
        e.Add(new FeedEvent { To = new Point3(s.X2, s.Y2, z), Feed = s.Feed });
        e.Add(new RapidEvent { To = new Point3(s.X2, s.Y2, s.ApproachZ) });
    }

    /// <summary>
    /// Yatay testere kesimi. Düzlem orijini profilin altında (Z = -taşma) olduğundan testere merkezi
    /// yerel Y = yarıçapta iken kesim tüm yüksekliği geçer. Yaklaşma: yarıçap + yükseklik + taşma + boşluk.
    /// </summary>
    public static SawCutEvent Saw(SawCutOperation c, Tool saw, Profile profile, Part part)
    {
        var radius = saw.Diameter / 2;
        return new SawCutEvent
        {
            End = c.End == CutEnd.Head ? Face.Head : Face.Tail,
            CutX = c.End == CutEnd.Head ? part.StartX : part.EndX,
            PlungeY = radius,
            ApproachY = radius + profile.Height + c.Overcut + c.Clearance,
            CutLength = -profile.Width,
            PlungeFeed = c.PlungeFeed,
            CutFeed = c.CutFeed,
            RetractFeed = c.RetractFeed,
        };
    }
}
