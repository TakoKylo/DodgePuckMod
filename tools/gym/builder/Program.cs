using System.Diagnostics;
using System.Numerics;

Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
var watch = Stopwatch.StartNew();
string here = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));   // gym\
string made = Path.Combine(here, "out");
Directory.CreateDirectory(made);
string task = args.Length > 0 ? args[0] : "";
float quality = args.Length > 1 && float.TryParse(args[1], out float q) ? q : 1f;
switch (task)
{
    case "art":
        Art.Print().Picture().Save(Path.Combine(made, "print.png"));
        Art.Painted().Picture().Save(Path.Combine(made, "letters.png"), true);
        break;
    case "textures":
        Textures.Make(Path.Combine(here, "sources"), args.Length > 1 ? args[1] : Path.Combine(here, "sources", "wood.jpg"), Path.Combine(made, "textures"));
        break;
    case "look":        // a rough picture of the model, without the game: look <quality>
    {
        var print = Art.Print(); var letters = Art.Painted();
        var model = Hall.Build(print, letters);
        Count(model);
        var baker = Bake(model, print.Picture(), quality);
        View(baker, "side", new(-6, 1.9f, 6), new(22, 1.4f, 14)); View(baker, "corner", new(4, 1.9f, 26), new(17, 1.4f, 43));
        View(baker, "high", new(-12, 9, 2), new(8, 0, 40)); View(baker, "long", new(3, 1.9f, -34), new(0, 2.5f, 45));
        View(baker, "red", new(5, 1.9f, -22), new(-6, 3f, -45)); View(baker, "outside", new(24.2f, 3.2f, 24), new(29, 0.6f, 45));
        break;
    }
    case "hall":        // the model, its light and what the floor mirrors: hall <quality>
    {
        var print = Art.Print(); var letters = Art.Painted(); var picture = print.Picture();
        picture.Save(Path.Combine(made, "textures/print.png")); letters.Picture().Save(Path.Combine(made, "textures/letters.png"), true);
        var model = Hall.Build(print, letters);
        Count(model);
        var baker = Bake(model, picture, quality);
        Export.Write(model, baker, Path.Combine(made, "hall"), quality > 0.5f ? 2048 : 1024);
        break;
    }
    case "ball":        // the ball's two cube maps and the writing on it
        Ball.Make(Path.Combine(here, "sources"), Path.Combine(made, "ball"));
        break;
    case "balllight":   // the light on something the size of a ball, by the way it faces: balllight <quality>
    {
        var print = Art.Print(); var letters = Art.Painted();
        var baker = Bake(Hall.Build(print, letters), print.Picture(), quality);
        foreach (var at in new Vector3[] { new(0, 0.3f, 0), new(3.5f, 0.3f, 4), new(10, 0.3f, 12), new(18, 0.3f, 25), new(0, 0.3f, 20), new(-20, 0.3f, -14), new(6, 0.3f, 36), new(-6, 0.3f, -36), new(0, 1.6f, 6) })
            Console.WriteLine($"{at,-18} " + string.Join("  ", new[] { ("up", Vector3.UnitY), ("down", -Vector3.UnitY), ("+x", Vector3.UnitX), ("-x", -Vector3.UnitX), ("+z", Vector3.UnitZ), ("-z", -Vector3.UnitZ) }.Select(n => { var l = baker.Lit(at, n.Item2); return $"{n.Item1} {l.X:0.00} {l.Y:0.00} {l.Z:0.00}"; })));
        break;
    }
    default: Console.WriteLine("art | textures | look <quality> | hall <quality> | ball | balllight <quality>"); break;
}
Console.WriteLine($"{task} done in {watch.Elapsed.TotalSeconds:0.0} s");

static void Count(Model model)
{
    foreach (var (mat, part) in model.Parts) Console.WriteLine($"  {mat,-10} {part.Vertices.Count,7} corners {part.Indices.Count / 3,7} triangles");
    Console.WriteLine($"  {model.Parts.Where(p => p.Key != Mat.Proxy).Sum(p => p.Value.Indices.Count / 3)} triangles in all, {model.Charts.Count} charts");
}

static Baker Bake(Model model, Img print, float quality)
{
    foreach (var chart in model.Charts) chart.Density *= MathF.Sqrt(quality);
    var baker = new Baker(model) { LampRadiance = 25f, DirectRays = (int)(96 * quality) + 24, BounceRays = (int)(144 * quality) + 32 };
    for (int row = 0; row < Hall.Rows; row++) foreach (int side in new[] { 1, -1 }) foreach (var (x, y) in new[] { (Hall.OuterLamp, 8.6f), (Hall.InnerLamp, 11.27f) })
        baker.Lamps.Add(new(new Vector3(side * x, y, Hall.LampZ(row)), 1.25f));
    var small = print.Resize(512, 512);
    // Less colourful than they are: a ceiling as orange as real light would make it looks wrong on a screen.
    Vector4 wood = Model.Rgb(196, 162, 128), blue = Model.Rgb(96, 106, 138), red = Model.Rgb(152, 104, 98);
    baker.Albedo = (mat, p, uv) => mat switch
    {
        Mat.Floor => MathF.Abs(p.Z) < 29f ? wood : p.Z > 0f ? blue : red,
        Mat.Print or Mat.Cloth => small.Uv(uv.X, 1f - uv.Y),
        _ => Vector4.One,
    };
    baker.Run();
    return baker;
}

void View(Baker baker, string name, Vector3 from, Vector3 to)
{
    const int w = 960, h = 540;
    var (along, side, up) = Model.Axes(to - from);
    float k = MathF.Tan(80f / 2f * MathF.PI / 180f);
    var img = new Img(w, h);
    Parallel.For(0, h, y =>
    {
        for (int x = 0; x < w; x++)
        {
            var sum = Vector3.Zero;
            foreach (var (dx, dy) in new[] { (0.3f, 0.1f), (0.9f, 0.4f), (0.1f, 0.6f), (0.6f, 0.9f) })
            {
                var d = Vector3.Normalize(along + side * ((x + dx) / w * 2f - 1f) * k * w / h + up * (1f - (y + dy) / h * 2f) * k);
                sum += Vector3.Min(baker.Look(from, d), Vector3.One);
            }
            img.P[y * w + x] = new Vector4(sum / 4f, 1f);
        }
    });
    img.Save(Path.Combine(made, "look-" + name + ".png"));
}
