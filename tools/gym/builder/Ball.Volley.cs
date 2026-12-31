using System.Numerics;

/// <summary>The ball volleyball is played with: the same as those that lie around (Ball.Skins), in two cube maps like the dodgeball's.</summary>
static partial class Ball
{
    public static void Volleyball(string sources, string to)
    {
        var maps = Read(sources); var words = Printed(); Directory.CreateDirectory(to); float r = Size(Kind.Volley);
        Skin At(Vector3 d) => Of(maps, words, Kind.Volley, d);

        var slopes = new Vector4[6 * Fine * Fine]; var square = new Vector4[slopes.Length]; const float e = 0.0016f; const int fine = 2;
        Parallel.For(0, 6 * Fine, line =>
        {
            int face = line / Fine, y = line % Fine;
            for (int x = 0; x < Fine; x++)
            {
                var sum = Vector3.Zero; float squares = 0f, open = 0f;
                for (int s = 0; s < fine * fine; s++)
                {
                    var d = Direction(face, x + (s % fine + 0.5f) / fine, y + (s / fine + 0.5f) / fine, Fine);
                    var t = Vector3.Normalize(MathF.Abs(d.Y) < 0.9f ? Vector3.Cross(Vector3.UnitY, d) : Vector3.Cross(Vector3.UnitX, d)); var b = Vector3.Cross(d, t); var here = At(d);
                    var slope = t * ((At(Vector3.Normalize(d + t * e)).Height - here.Height) / (e * r)) + b * ((At(Vector3.Normalize(d + b * e)).Height - here.Height) / (e * r));
                    float steep = slope.Length(); if (steep > Steepest) slope *= Steepest / steep; sum += slope; squares += slope.LengthSquared(); open += here.Open;
                }
                slopes[line * Fine + x] = new Vector4(sum, open) / (fine * fine); square[line * Fine + x] = new Vector4(squares / (fine * fine));
            }
        });
        var skin = new Vector4[6 * Coarse * Coarse];
        Parallel.For(0, 6 * Coarse, line =>
        {
            int face = line / Coarse, y = line % Coarse;
            for (int x = 0; x < Coarse; x++)
            {
                var sum = Vector4.Zero; const int n = 3; for (int s = 0; s < n * n; s++) { var one = At(Direction(face, x + (s % n + 0.5f) / n, y + (s / n + 0.5f) / n, Coarse)); sum += new Vector4(one.Color, one.Smooth); }
                skin[line * Coarse + x] = Vector4.Clamp(sum / (n * n), Vector4.Zero, Vector4.One);
            }
        });
        Console.WriteLine($"volleyball, average {ToRgb(skin)}"); Files(slopes, square, skin, to); Look(skin, slopes, Path.Combine(to, "look.png"));
    }
}
