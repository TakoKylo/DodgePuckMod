using System.Numerics;
using static Model;

sealed partial class Hall
{
    // ---- what the arena leaves standing: it isn't shown, but it stops light ----

    void Arena()
    {
        Use(Mat.Proxy, Dim(Vector4.One, 0.06f), null, 0f);
        foreach (int side in new[] { 1, -1 })
        {
            m.Box(new(-1.875f, 7.25f, side * 52.5f), new(1.875f, 8.75f, side * 52.36f));
            foreach (float z in new[] { 10.5f, 31.5f }) m.Box(new(-0.9f, 10.4f, side * z - 0.9f), new(0.9f, 12.4f, side * z + 0.9f));
            // The goal: posts, and its frame behind
            float g = side * 40.95f, back = side * 42.7f;
            foreach (int hand in new[] { 1, -1 }) { m.Beam(new(hand * 1.84f, 0f, g), new(hand * 1.84f, 1.75f, g), 0.1f, 0.1f); m.Beam(new(hand * 1.84f, 0.06f, g), new(hand * 1.3f, 0.06f, back), 0.1f, 0.1f); }
            m.Beam(new(-1.84f, 1.75f, g), new(1.84f, 1.75f, g), 0.1f, 0.1f); m.Beam(new(-1.3f, 0.06f, back), new(1.3f, 0.06f, back), 0.1f, 0.1f);
        }
        // The lamps, and their hoods
        for (int row = 0; row < Rows; row++) foreach (int side in new[] { 1, -1 }) foreach (var (x, y) in new[] { (OuterLamp, OuterLampY), (InnerLamp, InnerLampY) }) { var disc = Lamp.Disc(zone, new(side * x, y, LampZ(row)), -Y, LampRadius, new Vector3(1f, 0.97f, 0.9f) * 25f); disc.Zones |= Lamp.Bit(Zone.Outside); lamps.Add(disc); }
        for (int row = 0; row < Rows; row++) foreach (int side in new[] { 1, -1 }) foreach (var (x, y) in new[] { (OuterLamp, 8.61f), (InnerLamp, 11.28f) })
            m.Lathe(new(side * x, y + 0.02f, LampZ(row)), Vector3.UnitY, [new(1.3f, 0f), new(0.5f, 0.3f), new(0f, 0.32f)], 8);
    }
}
