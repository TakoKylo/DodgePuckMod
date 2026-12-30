using System.Globalization;
using System.Numerics;
using System.Reflection;

/// <summary>Single things of the hall on a table in good light, to look at them from close by without baking all of it.</summary>
static class Studio
{
    const int W = 640, H = 560;

    /// <summary>
    /// what: the hall's methods with what they are given, e.g. "Bin(true,3)" or "Mug(mug rock,Navy)", ";" between them. "wall:" before
    /// one puts a wall behind it. from: degrees around it, degrees up, how near (1 = just fits), and how high to look (0 to 1).
    /// </summary>
    public static void Take(Art art, string textures, string what, float[] from, string to)
    {
        var skins = new Skins(textures); var names = what.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries); int cols = names.Length < 4 ? names.Length : names.Length < 9 ? (names.Length + 1) / 2 : 4, rows = (names.Length + cols - 1) / cols; var sheet = new Img(cols * W, rows * H);
        for (int k = 0; k < names.Length; k++)
        {
            var model = new Model(); var lamps = new List<Lamp>(); var hall = new Hall(model, lamps, art); bool wall = names[k].StartsWith("wall:"); string name = wall ? names[k][5..] : names[k]; hall.Show(() => Call(hall, name));
            Vector3 low = new(1e9f), high = new(-1e9f); foreach (var v in model.Parts.Values.Where(p => p.Mat is not (Mat.Halo or Mat.Proxy)).SelectMany(p => p.Vertices)) { low = Vector3.Min(low, v.P); high = Vector3.Max(high, v.P); }
            int triangles = model.Parts.Values.Where(p => !p.IsRough).Sum(p => p.Indices.Count / 3), rough = model.Parts.Values.Where(p => p.IsRough).Sum(p => p.Indices.Count / 3); hall.Room(low, high, wall);
            var middle = new Vector3((low.X + high.X) / 2f, low.Y + (high.Y - low.Y) * (from.Length > 3 ? from[3] : 0.5f), (low.Z + high.Z) / 2f); float round = (high - low).Length() / 2f, a = from[0] * MathF.PI / 180f, b = from[1] * MathF.PI / 180f; const float fov = 34f; var eye = middle + new Vector3(MathF.Sin(a) * MathF.Cos(b), MathF.Sin(b), -MathF.Cos(a) * MathF.Cos(b)) * (round / MathF.Sin(fov * MathF.PI / 360f) / from[2]);
            var key = Vector3.Normalize(new Vector3(-0.5f, 1f, -0.75f)); lamps.Add(Lamp.Disc(Zone.Hall, middle + key * round * 6f, -key, round * 1.6f, new Vector3(1f, 0.97f, 0.92f) * 13f));
            var baker = new Baker(model) { Albedo = skins.At, DirectRays = 48, BounceRays = 56, Bounces = 2 }; baker.Lamps.AddRange(lamps); baker.Run();
            var img = Pictures.One(baker, eye, middle, fov, W, H); for (int y = 0; y < H; y++) Array.Copy(img.P, y * W, sheet.P, (k / cols * H + y) * cols * W + k % cols * W, W); Console.WriteLine($"  {name}: {triangles} triangles, {rough} from afar, {high.X - low.X:0.000} x {high.Y - low.Y:0.000} x {high.Z - low.Z:0.000} m");
        }
        Directory.CreateDirectory(Path.GetDirectoryName(to)); sheet.Save(to); Console.WriteLine(to);
    }

    /// <summary>"Name(a,b)": the method called so, with numbers, true and false, colours by their names, or words. Other words follow as they are.</summary>
    static void Call(Hall hall, string text)
    {
        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy; int open = text.IndexOf('('); string name = open < 0 ? text : text[..open]; var given = open < 0 ? [] : text[(open + 1)..text.LastIndexOf(')')].Split(',', StringSplitOptions.TrimEntries).Where(s => s != "").ToArray();
        object Of(string s, Type t)
        {
            t = Nullable.GetUnderlyingType(t) ?? t; if (t == typeof(string)) return s == "null" ? null : s; if (t == typeof(float)) return float.Parse(s, CultureInfo.InvariantCulture); if (t == typeof(int)) return int.Parse(s); if (t == typeof(bool)) return bool.Parse(s); if (t.IsEnum) return Enum.Parse(t, s);
            if (t == typeof(Vector4)) return typeof(Hall).GetField(s, any)?.GetValue(hall) ?? typeof(Builder).GetField(s, any)?.GetValue(hall) ?? throw new Exception("no colour " + s); throw new Exception("can't give a " + t.Name);
        }
        foreach (var method in typeof(Hall).GetMethods(any).Where(x => x.Name == name && x.GetParameters().Length >= given.Length && x.GetParameters().Skip(given.Length).All(p => p.HasDefaultValue)))
        {
            object[] with; try { with = method.GetParameters().Select((p, i) => i < given.Length ? Of(given[i], p.ParameterType) : p.DefaultValue).ToArray(); } catch { continue; }
            method.Invoke(hall, with); return;
        }
        throw new Exception("nothing called " + text);
    }
}

sealed partial class Hall
{
    /// <summary>One thing by itself, far away from the hall, where light comes from everywhere.</summary>
    public void Show(Action build) => Group("shown", new(500f, 0f, 0f), () => In(Stand(new(500f, 0f, 0f), Z), () => Twice(build)));

    /// <summary>A floor under it, and a wall behind it if it hangs on one.</summary>
    public void Room(Vector3 low, Vector3 high, bool wall)
    {
        float far = MathF.Max(1f, (high - low).Length()) * 2.5f, density = 90f / far; On(Mat.Paint, Rgb(150, 156, 162, 0.4f)); Clad("table", new(500f - far, low.Y - 0.0004f, -far), X * (2f * far), Z * (2f * far), density);
        On(Mat.Paint, Rgb(214, 206, 188, 0.4f)); if (wall) Clad("wall", new(500f - far, low.Y - 0.0004f, 0.0003f), X * (2f * far), Y * (2f * far), density);
    }
}
