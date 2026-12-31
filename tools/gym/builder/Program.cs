using System.Diagnostics;
using System.Globalization;
using System.Numerics;

static class Program
{
    public static readonly string Home = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));   // gym\
    static string Out(string what) => Path.Combine(Home, "out", what);

    /// <summary>From where the hall is mirrored, and the box that picture is stretched over.</summary>
    static Room Mirror(int pixels) => new(new(0f, 2f, 0f), new(-Hall.HX, 0f, -Hall.HZ), new(Hall.HX, Hall.Roof, Hall.HZ), pixels);

    static int Main(string[] args)
    {
        try { Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal; } catch { }
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture; CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var watch = Stopwatch.StartNew();
        switch (args.FirstOrDefault())
        {
            case "textures": Textures.Make(Path.Combine(Home, "sources"), args.Length > 1 ? args[1] : Path.Combine(Home, "sources", "wood.jpg"), Out("textures")); break;
            case "art": Art.Make(Out("textures")); break;
            // hall <quality> [pictures, e.g. corner,high]: without an export when pictures are asked for
            case "hall": Bake(float.Parse(args[1]), args.Length > 2 ? args[2].Split(',') : null); break;
            // check [hall|outside] [eyes]: looks around everywhere for holes, surfaces seen from behind, and two surfaces in one place
            case "check" when args.Length > 1 && args[1] == "windows": Check.Windows(Make().Item1, 60000); break;
            case "check" when args.Length > 2 && args[1] == "at": { var n = args[2].Split(',').Select(v => float.Parse(v, CultureInfo.InvariantCulture)).ToArray(); Check.Run(Make(true).Item1, 120000, Zone.Hall, new Vector3(n[0], n[1], n[2])); break; }
            case "check": { var (model, _) = Make(true); foreach (var zone in new[] { Zone.Hall, Zone.Outside }) if (args.Length < 2 || args[1] == zone.ToString().ToLowerInvariant()) Check.Run(model, args.Length > 2 ? int.Parse(args[2]) : 30000, zone); break; }
            // ask <view of shots.txt> <x,y in 1600x900>...: which lamps reach a place in one of the pictures
            case "ask": Ask(args[1], args.Skip(2).ToArray()); break;
            // places <x,y,z> [radius]: where the light of the corners around there is measured
            case "places": { var (model, lamps) = Make(); var at = args[1].Split(',').Select(float.Parse).ToArray(); var baker = new Baker(model); baker.Lamps.AddRange(lamps); baker.Places(new Vector3(at[0], at[1], at[2]), args.Length > 2 ? float.Parse(args[2]) : 0.3f); break; }
            // costs [how many]: with COSTS set, which things take the most triangles
            case "costs": { var (model, _) = Make(); Console.WriteLine($"{model.Count / 1000}k triangles"); foreach (var (key, had) in Builder.Costs.OrderByDescending(c => c.Value.triangles).Take(args.Length > 1 ? int.Parse(args[1]) : 60)) Console.WriteLine($"{had.triangles / 1000f,8:0.0}k  {had.times,4} x {had.triangles / Math.Max(1, had.times),6}  {key}"); break; }
            // loose [outside]: what hangs in the air
            case "loose": Loose.Run(Make(true).Item1, args.Length > 1 ? Zone.Outside : Zone.Hall); break;
            // through [outside] [0 to 9] [parts of names...]: which groups of things go through each other, and how deep. From 1 on also the things inside a group
            case "through": { bool outside = args.Length > 1 && args[1] == "outside"; var rest = args.Skip(outside ? 2 : 1).ToList(); int level = rest.Count > 0 && int.TryParse(rest[0], out int n) ? n : 0; if (rest.Count > 0 && int.TryParse(rest[0], out _)) rest.RemoveAt(0); Through.Run(Make(true).Item1, outside ? Zone.Outside : Zone.Hall, level, rest.ToArray()); break; }
            // rests [outside] [parts of names...]: what touches nothing, and what would tip over
            case "rests": { bool outside = args.Length > 1 && args[1] == "outside"; Rests.Run(Make(true).Item1, outside ? Zone.Outside : Zone.Hall, args.Skip(outside ? 2 : 1).ToArray()); break; }
            // who <x,y,z> [radius]: which lines of the code made what is there
            case "who": { var (model, _) = Make(true); var at = args[1].Split(',').Select(float.Parse).ToArray(); var spot = new Vector3(at[0], at[1], at[2]); float near = args.Length > 2 ? float.Parse(args[2]) : 0.1f; var found = new Dictionary<string, int>(); foreach (var part in model.Parts.Values) for (int i = 0; i + 2 < part.Indices.Count; i += 3) { var a = part.Vertices[part.Indices[i]].P; var b = part.Vertices[part.Indices[i + 1]].P; var c = part.Vertices[part.Indices[i + 2]].P; var low = Vector3.Min(a, Vector3.Min(b, c)); var high = Vector3.Max(a, Vector3.Max(b, c)); if (Vector3.Distance(Vector3.Clamp(spot, low, high), spot) > near) continue; string key = $"{part.Name}  {(part.Made.Count > i / 3 && part.Made[i / 3] >= 0 ? model.Lines[part.Made[i / 3]] : "?")}"; found[key] = found.GetValueOrDefault(key) + 1; } foreach (var (key, n) in found.OrderByDescending(f => f.Value).Take(25)) Console.WriteLine($"{n,6}  {key}"); break; }
            // stretch [how much] [outside]: textures that are drawn out
            case "stretch": Stretch.Run(Make(true).Item1, args.Contains("outside") ? Zone.Outside : Zone.Hall, args.Length > 1 && float.TryParse(args[1], out float much) ? much : 3f); break;
            // afar [how much coarser] [beginnings of names...]: what things are drawn with from afar, and what they would be drawn with by Afar.cs
            case "afar": { float off = args.Length > 1 && float.TryParse(args[1], out float f) ? f : 1f; var rest = args.Skip(off == 1f && args.Length > 1 && args[1] != "1" ? 1 : 2).ToArray(); var made = Make(false, false).Item1; Console.WriteLine($"modelled after {watch.Elapsed.TotalSeconds:0.0} s"); Afar.Run(made, n => rest.Length == 0 || rest.Any(n.StartsWith), off, true); break; }
            // formats: what is lost where the places on textures are kept in 16 bits (Export.Closer, Export.Mesh)
            case "formats": Export.Formats(Make(true).Item1); break;
            // views: out/views.txt, for every group of props from where to look at it so that it fills a picture (gym-lab/closeups.sh)
            case "views": Views(Make().Item1); break;
            // prop <methods of the hall, ";" between them> [degrees around, degrees up, how near, how high to look] [picture's name]
            case "prop": Studio.Take(Art.Load(Out("textures")), Out("textures"), args[1], args.Length > 2 ? args[2].Split(',').Select(float.Parse).ToArray() : [-32f, 20f, 1f], Path.Combine(Out("looks"), (args.Length > 3 ? args[3] : "props") + ".png")); break;
            // The skins of the balls that lie around
            case "balls": Ball.Skins(Path.Combine(Home, "sources"), Out("textures")); break;
            // The ball's two cube maps and the writing on it
            case "ball": Ball.Make(Path.Combine(Home, "sources"), Out("ball")); break;
            // volley <quality> [pictures]: the volleyball court that is put up in the hall. Without an export when pictures are asked for
            case "volley": Volley(float.Parse(args[1]), args.Length > 2 ? args[2].Split(',') : null); break;
            // volleyball: the two cube maps of the ball it is played with
            case "volleyball": Ball.Volleyball(Path.Combine(Home, "sources"), Out("volley")); break;
            // balllight <quality>: the light on something the size of a ball, by the way it faces
            case "balllight": BallLight(float.Parse(args[1])); break;
            default: Console.WriteLine("textures | art | hall <quality> [pictures] | check [hall|outside] [eyes] | loose [outside] | through [outside] [0 to 9] [names...] | rests [outside] [names...] | stretch [how much] [outside] | formats | places <x,y,z> [radius] | views | who <x,y,z> [radius] | ask <view> <x,y>... | afar [how much coarser] [names...] | costs [how many] | prop <methods> [angles] [name] | balls | ball | volley <quality> [pictures] | volleyball | balllight <quality>"); return 1;
        }
        Console.WriteLine($"{args[0]} done after {watch.Elapsed.TotalSeconds:0.0} s");
        return 0;
    }

    /// <summary>name=eye|what it looks at|fov, a line for each group: a little from the right and from above, as near as shows all of it.</summary>
    static void Views(Model model)
    {
        const float fov = 40f; var lines = new List<string>(); var boxes = new List<(string name, HashSet<(int, int, int)> cells)>(); float tan = MathF.Tan(fov / 2f * MathF.PI / 180f);
        foreach (var (name, front) in model.Fronts)
        {
            var all = model.Parts.Values.Where(p => p.Own == name && p.Zone == Zone.Hall).SelectMany(p => p.Vertices).Select(v => v.P).ToArray(); if (all.Length == 0) continue;
            Vector3 low = all.Aggregate(Vector3.Min), high = all.Aggregate(Vector3.Max), middle = (low + high) / 2f, side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, front)), eye = middle;
            var back = Vector3.Normalize(Vector3.Normalize(new Vector3(front.X, 0f, front.Z)) * 0.88f + side * 0.3f + Vector3.UnitY * 0.36f); var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, -back)); var up = Vector3.Cross(-back, right);
            for (float far = 0.3f; far < 14f; far += 0.05f) { eye = middle + back * far; if (all.All(p => { var d = p - eye; float z = Vector3.Dot(d, -back); return z > 0.1f && MathF.Abs(Vector3.Dot(d, right)) < z * tan * 1.7f && MathF.Abs(Vector3.Dot(d, up)) < z * tan * 0.95f; })) break; }
            // Which places it fills, in cubes of 5 cm that are inside or on its surface: vertices alone will do for things as fine as these
            boxes.Add((name["Near ".Length..], all.Select(v => ((int)MathF.Floor(v.X * 20f), (int)MathF.Floor(v.Y * 20f), (int)MathF.Floor(v.Z * 20f))).ToHashSet()));
            // What goes through a floor or a wall, or stands above the floor
            float foot = middle.Y > 3.7f || model.Pivots[name].Y > 3.89f ? Hall.Foot_ : Hall.FloorY; bool above = MathF.Abs(model.Pivots[name].Z) > 45.9f; if (above && model.Pivots[name].Y < 3.7f && high.Y > 3.7f || low.Y < foot - 0.05f || low.Y > foot + 0.02f && low.Y < foot + 0.3f || high.X > Hall.HX + 0.01f || low.X < -Hall.HX - 0.01f || high.Z > Hall.HZ + 0.01f || low.Z < -Hall.HZ - 0.01f || !above && foot < 1f && MathF.Max(high.Z, -low.Z) > Hall.HL + 0.01f) Console.WriteLine($"  {name["Near ".Length..],-26} x {low.X:0.00} to {high.X:0.00}, y {low.Y:0.00} to {high.Y:0.00}, z {low.Z:0.00} to {high.Z:0.00}");
            eye = Vector3.Clamp(eye, new(-Hall.HX + 0.3f, 0.2f, -Hall.HZ + 0.3f), new(Hall.HX - 0.3f, Hall.Roof - 0.4f, Hall.HZ - 0.3f)); string F(Vector3 v) => $"{v.X:0.00},{v.Y:0.00},{v.Z:0.00}"; lines.Add($"{name["Near ".Length..].Replace(' ', '-').Replace('=', '-')}={F(eye)}|{F(middle)}|{fov:0}");
        }
        var where = new Dictionary<(int, int, int), List<int>>(); for (int i = 0; i < boxes.Count; i++) foreach (var cell in boxes[i].cells) { if (!where.TryGetValue(cell, out var who)) where[cell] = who = new(); who.Add(i); }
        var both = new Dictionary<(int, int), int>(); foreach (var who in where.Values) for (int a = 0; a < who.Count; a++) for (int b = a + 1; b < who.Count; b++) both[(who[a], who[b])] = both.GetValueOrDefault((who[a], who[b])) + 1;
        foreach (var ((a, b), n) in both.Where(p => p.Value >= 3).OrderByDescending(p => p.Value)) Console.WriteLine($"  {n,4} places shared by {boxes[a].name} ({boxes[a].cells.Count}) and {boxes[b].name} ({boxes[b].cells.Count})");
        File.WriteAllLines(Out("views.txt"), lines); Console.WriteLine(lines.Count + " groups");
    }

    static (Model, List<Lamp>) Make(bool traced = false, bool afar = true)
    {
        var art = Art.Load(Out("textures")); var model = new Model { Traced = traced }; var lamps = new List<Lamp>();
        new Hall(model, lamps, art).Build(); if (Environment.GetEnvironmentVariable("INSIDE") == null) new Outside(model, lamps, art).Build(); if (art.Unused.Any()) Console.WriteLine("pictures nobody asked for: " + string.Join(", ", art.Unused)); if (afar) Afar.Run(model, _ => true); return (model, lamps);
    }

    static Dictionary<string, string[]> Shots() => File.ReadAllLines(Path.Combine(Home, "shots.txt")).Select(l => l.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Where(p => p.Length > 3 && !p[0].StartsWith('#')).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.Last());
    static Vector3 V(string s) { var n = s.Split(',').Select(float.Parse).ToArray(); return new Vector3(n[0], n[1], n[2]); }

    static void Ask(string view, string[] places)
    {
        var (model, lamps) = Make(); var baker = new Baker(model); baker.Lamps.AddRange(lamps); var p = Shots()[view]; var (along, side, up) = Model.Axes(V(p[2]) - V(p[1])); float tan = MathF.Tan(float.Parse(p[3]) * MathF.PI / 360f);
        foreach (var place in places) { var at = place.Split(',').Select(float.Parse).ToArray(); float a = at[0] / 1600f * 2f - 1f, b = 1f - at[1] / 900f * 2f; Console.WriteLine(view + " " + place); baker.Ask(V(p[1]), Vector3.Normalize(along + side * (a * tan * 16f / 9f) + up * (b * tan)), Zone.Hall); }
    }

    static Baker Light(Model model, List<Lamp> lamps, float quality)
    {
        foreach (var chart in model.Charts) chart.Density *= MathF.Min(1.5f, MathF.Sqrt(quality)); quality = MathF.Min(quality, 1.25f);
        var baker = new Baker(model) { Albedo = new Skins(Out("textures")).At, DirectRays = Math.Max(20, (int)(110 * quality)), BounceRays = Math.Max(24, (int)(200 * quality)), Bounces = quality < 0.2f ? 2 : 4 };
        baker.Lamps.AddRange(lamps); baker.Run(); return baker;
    }

    static void Bake(float quality, string[] pictures)
    {
        var watch = Stopwatch.StartNew(); var (model, lamps) = Make();
        Console.WriteLine($"modelled after {watch.Elapsed.TotalSeconds:0.0} s: {model.Count / 1000}k triangles, {lamps.Count} lamps, {model.Charts.Count} charts; " + string.Join(", ", model.Parts.Values.Where(p => p.Own == null).OrderByDescending(p => p.Indices.Count).Select(p => $"{p.Name} {p.Indices.Count / 3000f:0.0}k")));
        var baker = Light(model, lamps, quality);
        foreach (var name in model.Charts.Select(c => c.Name).Distinct().Where(n => !n.Contains(' '))) { var c = model.Charts.Where(x => x.Name == name).SelectMany(x => x.Light).ToArray(); if (c.Length > 0) { var mean = c.Aggregate(Vector3.Zero, (a, b) => a + b) / c.Length; var sorted = c.Select(Baker.Luma).OrderBy(x => x).ToArray(); Console.WriteLine($"  light on {name}: {mean.X:0.00} {mean.Y:0.00} {mean.Z:0.00}, from {sorted[sorted.Length / 20]:0.00} to {sorted[sorted.Length * 19 / 20]:0.00}"); } }
        if (pictures != null) Pictures.Take(baker, Shots(), pictures, Out("looks")); else Export.Write(model, baker, Out("hall"), Mirror(256), quality > 0.5f ? 2048 : 1024);
        Console.WriteLine($"baked after {watch.Elapsed.TotalSeconds:0.0} s");
    }

    /// <summary>
    /// The hall gives the light and the shadows, but only what belongs to the court is written: lit at its corners, for the materials that
    /// the hall has in the game already. The hall's own light stays as it is, so nothing here throws a shadow on its floor (that is the shader's work).
    /// </summary>
    static void Volley(float quality, string[] pictures)
    {
        var watch = Stopwatch.StartNew(); var art = Art.Load(Out("textures")); var model = new Model(); var lamps = new List<Lamp>(); new Hall(model, lamps, art).Build(); int before = model.Count, had = lamps.Count;
        new Hall(model, lamps, art).Volleyball(); bool Mine(string own) => own != null && (Hall.VolleyParts.Contains(own) || own.StartsWith("Near " + Hall.VolleyThings) || own.StartsWith(Builder.Far + Hall.VolleyThings));
        if (lamps.Count != had) throw new InvalidOperationException("a lamp of the court would not shine on the hall"); Afar.Run(model, n => n.StartsWith(Hall.VolleyThings));
        Console.WriteLine($"modelled after {watch.Elapsed.TotalSeconds:0.0} s: {(model.Count - before) / 1000}k triangles of {model.Count / 1000}k");
        foreach (var chart in model.Charts) chart.Density *= 0.4f;
        var baker = new Baker(model) { Albedo = new Skins(Out("textures")).At, DirectRays = Math.Max(24, (int)(160 * quality)), BounceRays = Math.Max(24, (int)(240 * quality)), Bounces = quality < 0.2f ? 2 : 3, Only = p => Mine(p.Own) };
        baker.Lamps.AddRange(lamps); baker.Run(); Console.WriteLine($"baked after {watch.Elapsed.TotalSeconds:0.0} s");
        if (pictures != null) { Pictures.Take(baker, Shots(), pictures, Out("looks")); return; }
        var hall = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(Out("hall"), "gym.json"))).RootElement.GetProperty("zones").EnumerateArray().First(z => z.GetProperty("name").GetString() == nameof(Zone.Hall));
        Export.Set(model, Out("volley"), hall.GetProperty("width").GetInt32(), hall.GetProperty("height").GetInt32(), Mine);
    }

    static void BallLight(float quality)
    {
        var (model, lamps) = Make(); var baker = Light(model, lamps, quality);
        foreach (var at in new Vector3[] { new(0, 0.3f, 0), new(3.5f, 0.3f, 4), new(10, 0.3f, 12), new(18, 0.3f, 25), new(0, 0.3f, 20), new(-20, 0.3f, -14), new(6, 0.3f, 36), new(-6, 0.3f, -36), new(0, 1.6f, 6) })
            Console.WriteLine($"{at,-18} " + string.Join("  ", new[] { ("up", Vector3.UnitY), ("down", -Vector3.UnitY), ("+x", Vector3.UnitX), ("-x", -Vector3.UnitX), ("+z", Vector3.UnitZ), ("-z", -Vector3.UnitZ) }.Select(n => { var l = baker.Lit(at, n.Item2, Zone.Hall); return $"{n.Item1} {l.X:0.00} {l.Y:0.00} {l.Z:0.00}"; })));
    }
}

/// <summary>The materials' colours for the bake and for pictures: small copies are enough. The court's floor by the parts it is painted in.</summary>
sealed class Skins
{
    readonly Dictionary<Mat, (Img img, float scale)> all = new();

    public Skins(string folder)
    {
        foreach (var (mat, img, scale) in Textures.Of.AsParallel().Select(p => { var img = Img.Load(Path.Combine(folder, p.Value.file + ".png")); return (p.Key, p.Key is Mat.Print or Mat.Felt ? img.Resize(2048, 1792) : p.Key == Mat.Small ? img.Resize(1024, 1792) : p.Key == Mat.Balls ? img.Resize(1024, 1024) : img.Resize(256, 256), p.Value.own ? 1f : 1f / Textures.Even); }).ToList()) all[mat] = (img, scale);
    }

    // Less colourful than they are: a ceiling as orange as real light would make it looks wrong on a screen
    static readonly Vector4 Wood = Model.Rgb(196, 162, 128), Blue = Model.Rgb(96, 106, 138), Red = Model.Rgb(152, 104, 98);

    public Vector4 At(Mat mat, Vector3 place, Vector2 uv)
    {
        if (mat == Mat.Floor) return MathF.Abs(place.Z) < 29f ? Wood : place.Z > 0f ? Blue : Red; if (!all.TryGetValue(mat, out var skin)) return Vector4.One;
        return skin.img[(int)MathF.Floor(uv.X * skin.img.W), (int)MathF.Floor((1f - uv.Y) * skin.img.H)] * skin.scale;
    }
}

/// <summary>Quick pictures of the model with its light, without the game: rays from an eye.</summary>
static class Pictures
{
    public static void Take(Baker baker, Dictionary<string, string[]> shots, string[] names, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var name in names)
        {
            var p = shots[name]; Vector3 V(string s) { var n = s.Split(',').Select(float.Parse).ToArray(); return new Vector3(n[0], n[1], n[2]); }
            One(baker, V(p[1]), V(p[2]), float.Parse(p[3]), 1280, 720).Save(Path.Combine(to, name + ".png"));
        }
        Console.WriteLine("pictures: " + string.Join(" ", names));
    }

    public static Img One(Baker baker, Vector3 from, Vector3 at, float fov, int w, int h)
    {
        var img = new Img(w, h); var (along, side, up) = Model.Axes(at - from); float tan = MathF.Tan(fov * MathF.PI / 360f);
        Parallel.For(0, h, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount - 4) }, y =>
        {
            for (int x = 0; x < w; x++)
            {
                var sum = Vector3.Zero;
                for (int s = 0; s < 4; s++) { float a = (x + 0.25f + 0.5f * (s & 1)) / w * 2f - 1f, b = 1f - (y + 0.25f + 0.5f * (s >> 1)) / h * 2f; sum += Shown(baker.Look(from, Vector3.Normalize(along + side * (a * tan * w / h) + up * (b * tan)))); }
                img.P[y * w + x] = new Vector4(sum / 4f, 1f);
            }
        });
        return img;
    }

    static Vector3 Shown(Vector3 c)
    {
        c = Vector3.Max(c, Vector3.Zero); var over = Vector3.Max(c - new Vector3(0.7f), Vector3.Zero);
        static float E(float v) => 0.3f * (1f - MathF.Exp(-v / 0.3f));
        return Vector3.Min(c, new Vector3(0.7f)) + new Vector3(E(over.X), E(over.Y), E(over.Z));
    }
}
