using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Turns what the builder wrote (gym\out) into the gym's asset bundle. Run by unity.ps1.</summary>
public static class Gym
{
    const string Out = "../out/", Home = "Assets/Gym/", Made = "Assets/Gym/Made/";

    [Serializable] class Zone { public string name; public int width, height; }
    [Serializable] class Room { public int pixels; public Vector3 from, min, max; }
    [Serializable] class Part { public string name, zone, mat, own; public int corners, triangles; public Vector3 pivot; }
    [Serializable] class Place { public string name; public Vector3 at, towards; public Vector4 size; }
    [Serializable] class Info { public Room mirror; public Zone[] zones; public Part[] parts; public Place[] places; }

    static Info info;
    static bool best;

    /// <summary>
    /// The shapes lie in a few files, not each in its own: for hundreds of them Unity would take ten times as long.
    /// Each of these files, and each pile of pictures, becomes a bundle of its own. The game unpacks them side by side.
    /// </summary>
    static readonly List<(Mesh file, long bytes)> shapes = new List<(Mesh, long)>();
    const int ShapeFiles = 5, PictureFiles = 2;    // together Gym.Parts in the mod

    /// <summary>For trying things out: quicker, coarser compression.</summary>
    public static void Quick() { best = false; All(); }

    /// <summary>For what goes out.</summary>
    public static void Build() { best = true; All(); }

    static void All()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Vulkan });
        // By itself Unity squeezes places on textures into sixteen bits when it packs a bundle. What needs its 32 (Export.cs) has to keep them
        var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var squeeze = player.FindProperty("VertexChannelCompressionMask");
        if (squeeze.intValue != 0) { Debug.Log($"GYM vertex compression was {squeeze.intValue}, now off"); squeeze.intValue = 0; player.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); }
        // As text, a hundred megabytes of shapes take their time
        if (EditorSettings.serializationMode != SerializationMode.ForceBinary) EditorSettings.serializationMode = SerializationMode.ForceBinary;
        Directory.CreateDirectory(Made); Directory.CreateDirectory(Home + "Textures");
        info = JsonUtility.FromJson<Info>(File.ReadAllText(Out + "hall/gym.json"));

        Textures();
        Debug.Log($"GYM textures after {watch.Elapsed.TotalSeconds:0.0} s");
        var hall = info.zones.First(z => z.name == "Hall");
        var light = Raw("light-Hall", hall, TextureFormat.RGBAHalf, TextureFormat.BC6H); var toward = Raw("toward-Hall", hall, TextureFormat.RGBA32, TextureFormat.BC7);
        var materials = Materials(light, toward, Cube());
        Debug.Log($"GYM light after {watch.Elapsed.TotalSeconds:0.0} s");

        shapes.Clear(); for (int i = 0; i < ShapeFiles; i++) shapes.Add((null, 0L));
        // The hall's own pieces lie right under the root, called like what they are made of: the mod looks for some of them
        var root = new GameObject("Dodgeball Gym"); var own = new Dictionary<string, Transform>(); Transform outside = null;
        var clocks = new Dictionary<string, Transform>();
        foreach (var place in info.places.Where(p => p.name.StartsWith("clock")))
        {
            var clock = Child(root.transform, "Clock", place.at);
            // Looking at the wall: x to the right, so that a turn by minus an angle around z goes clockwise
            clock.localRotation = Quaternion.LookRotation(-place.towards, Vector3.up);
            clocks[place.name.Substring(6)] = clock;
        }
        foreach (var part in info.parts)
        {
            var material = materials[part.zone == "Outside" ? "Outside-" + part.mat : part.mat]; var mesh = Mesh(part.name);
            if (part.own.StartsWith("Hand "))
            {
                // "Hand hour 1": of the clock with this number. The mod turns "Hour", and what is in it with it
                var words = part.own.Split(' '); var clock = clocks[words[2]]; string name = char.ToUpperInvariant(words[1][0]) + words[1].Substring(1);
                var hand = clock.Find(name); if (!hand) hand = Child(clock, name, Vector3.zero);
                Piece(hand, part.mat, mesh, material).transform.localRotation = Quaternion.Inverse(clock.localRotation);
                continue;
            }
            var under = part.zone == "Outside" ? outside ? outside : outside = Child(root.transform, "Outside", Vector3.zero) : root.transform;
            if (part.own != "" && !own.TryGetValue(part.own, out var group)) own[part.own] = under = Child(under, part.own, part.pivot); else if (part.own != "") under = own[part.own];
            Piece(under, Named(part.mat), mesh, material);
        }
        // (The outside: parts for each side of the hall. The mod leaves out for whoever is inside what can't be seen from there: "Shell", and "Low" for whoever is lower than the windows. See Export.cs)
        // What stands around is there twice: in full for whoever comes close, and rough for everybody else. The mod sets from how far on, for the game's graphics settings
        var (groups, fineAll, roughAll) = Levels(own);
        PrefabUtility.SaveAsPrefabAsset(root, Made + "Gym.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"GYM prefab after {watch.Elapsed.TotalSeconds:0.0} s: {info.parts.Length} meshes, {info.parts.Sum(p => p.triangles) / 1000}k triangles, of these {fineAll:0}k close by and {roughAll:0}k from afar in {groups} groups");

        Directory.CreateDirectory("Build");
        var builds = new List<AssetBundleBuild> { new AssetBundleBuild { assetBundleName = "gym.bundle", assetNames = new[] { Made + "Gym.prefab" } } };
        void Apart(IEnumerable<string> what) => builds.Add(new AssetBundleBuild { assetBundleName = $"gym-{builds.Count}.bundle", assetNames = what.ToArray() });
        for (int i = 1; i <= ShapeFiles; i++) Apart(new[] { Made + $"shapes-{i}.asset" });
        // The pictures, the largest first, always to where there is least
        long Weight(string path) => AssetDatabase.LoadAssetAtPath<Texture>(path) is Texture t ? (long)t.width * t.height * (t is Texture2DArray stack ? stack.depth : t is Cubemap ? 6 : 1) / (t.graphicsFormat.ToString().Contains("BC4") ? 2 : 1) : 0L;
        var pictures = AssetDatabase.GetDependencies(Made + "Gym.prefab", true).Select(p => (path: p, size: Weight(p))).Where(p => p.size > 0).OrderByDescending(p => p.size).ThenBy(p => p.path).ToArray();
        var piles = Enumerable.Range(0, PictureFiles).Select(_ => new List<(string path, long size)>()).ToArray();
        foreach (var picture in pictures) piles.OrderBy(p => p.Sum(q => q.size)).First().Add(picture);
        foreach (var pile in piles) Apart(pile.Select(p => p.path));
        foreach (var old in Directory.GetFiles("Build", "gym*")) File.Delete(old);
        var bundle = BuildPipeline.BuildAssetBundles("Build", builds.ToArray(), (best ? BuildAssetBundleOptions.None : BuildAssetBundleOptions.ChunkBasedCompression) | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneWindows64);
        bool broken = !Shaders();
        var sizes = builds.Select(b => new FileInfo("Build/" + b.assetBundleName)).Select(f => f.Exists ? f.Length / 1e6 : 0.0).ToArray();
        Debug.Log($"GYM {(bundle && !broken ? "built" : "FAILED")}, {sizes.Sum():0.0} MB ({string.Join(" + ", sizes.Select(s => s.ToString("0.0")))}), after {watch.Elapsed.TotalSeconds:0.0} s");
        if (!bundle || broken) EditorApplication.Exit(1);
    }

    /// <summary>Puts "Near x" and "Far x" together, so that the game draws one or the other. How many there are, and their thousands of triangles.</summary>
    internal static (int groups, float fine, float rough) Levels(Dictionary<string, Transform> own)
    {
        int groups = 0; float fineAll = 0f, roughAll = 0f;
        foreach (var (name, near) in own.Where(o => o.Key.StartsWith("Near ")).Select(o => (o.Key, o.Value)).ToArray())
        {
            string plain = name.Substring(5); own.TryGetValue("Far " + plain, out var far); var both = Child(near.parent, Safe(plain), near.localPosition); near.SetParent(both, true); if (far) far.SetParent(both, true); near.name = "Near"; if (far) far.name = "Far";
            var group = both.gameObject.AddComponent<LODGroup>(); Renderer[] fine = near.GetComponentsInChildren<Renderer>(), rough = far ? far.GetComponentsInChildren<Renderer>() : Array.Empty<Renderer>(); group.SetLODs(new[] { new LOD(0.5f, fine), new LOD(0f, rough) }); group.RecalculateBounds(); group.SetLODs(new[] { new LOD(Mathf.Clamp(group.size / (group.size + 32f), 0.01f, 0.95f), fine), new LOD(0f, rough) });
            float K(Renderer[] of) => of.Sum(p => p.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)) / 3000f; groups++; fineAll += K(fine); roughAll += K(rough); Debug.Log($"GYM Near {plain}: {group.size:0.0} m, {fine.Length} pieces, {K(fine):0.0}k, from afar {rough.Length} pieces, {K(rough):0.0}k");
        }
        return (groups, fineAll, roughAll);
    }

    /// <summary>If the shaders are all right. What is wrong with them goes to the log.</summary>
    internal static bool Shaders()
    {
        bool fine = true;
        foreach (var path in Directory.GetFiles(Home, "*.shader"))
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path.Replace('\\', '/')); if (!shader || ShaderUtil.ShaderHasError(shader)) { Debug.Log("GYM FAILED shader " + path); fine = false; }
            foreach (var m in ShaderUtil.GetShaderMessages(shader)) Debug.Log($"GYM {shader.name}: {m.severity} {m.file}:{m.line} {m.message}".Replace('\n', ' '));
        }
        return fine;
    }

    /// <summary>Competitive Adjustments takes everything with "glass" in its name for the rink's, and can make that higher.</summary>
    static string Safe(string name) => name.Replace("Glass", "Pane").Replace("glass", "pane");
    internal static string Named(string mat) => mat == "Clear" ? "Panes" : mat;

    internal static Transform Child(Transform under, string name, Vector3 at)
    {
        var made = new GameObject(Safe(name)).transform; made.SetParent(under, false); made.localPosition = at; return made;
    }

    internal static MeshRenderer Piece(Transform under, string name, Mesh mesh, Material material)
    {
        var piece = Child(under, name, Vector3.zero).gameObject;
        piece.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = piece.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        renderer.allowOcclusionWhenDynamic = false;
        return renderer;
    }

    // ---- pictures ----

    static void Textures()
    {
        var changed = new List<string>();
        foreach (var from in Directory.GetFiles(Out + "textures", "*.png"))
        {
            string to = Home + "Textures/" + Path.GetFileName(from);
            if (File.Exists(to) && new FileInfo(to).Length == new FileInfo(from).Length && File.ReadAllBytes(to).SequenceEqual(File.ReadAllBytes(from)) && Importer(to) is TextureImporter had && Set(had, false)) continue;
            File.Copy(from, to, true);
            changed.Add(to);
        }
        AssetDatabase.Refresh();
        AssetDatabase.StartAssetEditing();
        foreach (var path in changed) { var importer = Importer(path); Set(importer, true); importer.SaveAndReimport(); }
        AssetDatabase.StopAssetEditing();
        Debug.Log("GYM pictures new: " + string.Join(" ", changed.Select(Path.GetFileNameWithoutExtension)));
    }

    static TextureImporter Importer(string path) => AssetImporter.GetAtPath(path) as TextureImporter;

    /// <summary>The settings of a picture. Without change: says if they were like this already.</summary>
    static bool Set(TextureImporter importer, bool change)
    {
        string name = Path.GetFileNameWithoutExtension(importer.assetPath);
        bool relief = name.EndsWith("_n"), data = relief || name is "marks" or "letters" or "frost", clamp = name is "court" or "letters" or "print" or "small" or "leaf", stack = name is "stuff" or "stuff_n";
        var format = name is "letters" or "frost" ? TextureImporterFormat.BC4 : TextureImporterFormat.BC7;
        var quality = best ? 100 : 0; int aniso = name is "boards" or "boards_n" or "court" or "tiles" ? 16 : name is "marks" ? 4 : 8;
        var settings = importer.GetPlatformTextureSettings("Standalone");
        if (!change) return stack == (importer.textureShape == TextureImporterShape.Texture2DArray) && settings.overridden && settings.format == format && settings.compressionQuality >= quality && importer.sRGBTexture == !data && importer.anisoLevel == aniso;
        importer.textureType = TextureImporterType.Default;
        if (stack)
        {
            // Pictures in rows, as the builder's Textures.Stack lays them out
            var all = new TextureImporterSettings(); importer.ReadTextureSettings(all); all.textureShape = TextureImporterShape.Texture2DArray; all.flipbookColumns = relief ? 4 : 3; all.flipbookRows = 2; importer.SetTextureSettings(all);
        }
        importer.sRGBTexture = !data;
        importer.alphaSource = relief || name is "letters" or "print" or "small" or "frost" ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = true;
        importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = aniso;
        importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; if (name is "frost" or "hills") importer.wrapModeV = TextureWrapMode.Clamp;
        // What is cut out keeps its size when it gets small
        importer.mipMapsPreserveCoverage = name == "leaf"; importer.alphaTestReferenceValue = 0.5f;
        importer.maxTextureSize = 4096;
        settings.overridden = true; settings.maxTextureSize = 4096; settings.format = format; settings.compressionQuality = quality;
        importer.SetPlatformTextureSettings(settings);
        return true;
    }

    static Texture Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture>(Home + "Textures/" + name + ".png") ?? throw new Exception("no picture " + name);

    static T Fresh<T>(T thing, string file) where T : UnityEngine.Object { if (AssetDatabase.LoadMainAssetAtPath(Made + file)) AssetDatabase.DeleteAsset(Made + file); return thing; }
    internal static T Keep<T>(T thing, string file) where T : UnityEngine.Object { AssetDatabase.CreateAsset(Fresh(thing, file), Made + file); return thing; }

    static Texture2D Raw(string name, Zone zone, TextureFormat format, TextureFormat packed)
    {
        var texture = new Texture2D(zone.width, zone.height, format, false, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 1 };
        texture.SetPixelData(File.ReadAllBytes(Out + "hall/" + name + ".bin"), 0);
        texture.Apply(false, false);
        EditorUtility.CompressTexture(texture, packed, best ? TextureCompressionQuality.Best : TextureCompressionQuality.Fast);
        texture.Apply(false, true);
        return Keep(texture, name + ".asset");
    }

    static Cubemap Cube()
    {
        // From the game if there is a picture of it from there (the lab's Cube), else from the builder
        bool game = File.Exists(Out + "cube.bin"); int n = game ? 256 : info.mirror.pixels;
        var bytes = File.ReadAllBytes(game ? Out + "cube.bin" : Out + "hall/mirror.bin");
        var cube = new Cubemap(n, TextureFormat.RGBAHalf, true) { name = "mirror" };
        for (int face = 0; face < 6; face++) cube.SetPixelData(bytes, 0, (CubemapFace)face, face * n * n * 8);
        cube.Apply(true, false);
        EditorUtility.CompressCubemapTexture(cube, TextureFormat.BC6H, best ? TextureCompressionQuality.Best : TextureCompressionQuality.Fast);
        cube.filterMode = FilterMode.Trilinear; cube.wrapMode = TextureWrapMode.Clamp;
        cube.Apply(false, true);
        Debug.Log($"GYM mirror from {(game ? "the game" : "the builder")}, {n} pixels");
        return Keep(cube, "mirror.asset");
    }

    // ---- materials ----

    static Shader Find(string shader) => AssetDatabase.LoadAssetAtPath<Shader>(Home + shader + ".shader") ?? throw new Exception("no shader " + shader);

    static Dictionary<string, Material> Materials(Texture2D light, Texture2D toward, Cubemap mirror)
    {
        var made = new Dictionary<string, Material>();
        Material New(string name, string shader)
        {
            var material = new Material(Find(shader)) { name = Named(name), enableInstancing = false };
            foreach (var (property, texture) in new (string, Texture)[] { ("_Light", light), ("_Toward", toward), ("_Mirror", mirror), ("_Marks", Picture("marks")), ("_Letters", Picture("letters")), ("_Frost", Picture("frost")) }) if (material.HasProperty(property)) material.SetTexture(property, texture);
            if (shader is "Things") foreach (var (property, picture) in new[] { ("_Small", "small"), ("_Print", "print"), ("_Balls", "balls"), ("_BallsRelief", "balls_n") }) material.SetTexture(property, Picture(picture));
            if (shader is "Things") Stacked(material);
            if (material.HasProperty("_LampPower")) material.SetFloat("_LampPower", 16f);
            made[name] = Keep(material, Named(name) + ".mat");
            return material;
        }
        // The pictures of paint, steel, rubber, cloth, wood and vinyl in one: the builder's Textures.Stack
        void Stacked(Material material) { material.SetTexture("_Stuffs", Picture("stuff")); material.SetTexture("_Reliefs", Picture("stuff_n")); }
        // "own": the picture has its own colours, others are grey and get theirs from the tint. "slice": it lies in the stack
        Material Solid(string mat, string picture, float smooth, float depth, float grime, bool own = false, float world = 0f, int slice = -1, string shader = "Surface")
        {
            var m = New(mat, shader); m.SetFloat("_Scale", own ? 1f : 1f / 0.6f); m.SetFloat("_Smooth", smooth); m.SetFloat("_Depth", depth);
            foreach (var (property, value) in new[] { ("_Grime", grime), ("_World", world), ("_Slice", slice) }) if (m.HasProperty(property)) m.SetFloat(property, value);
            if (picture != null) m.SetTexture("_Color", Picture(picture)); if (picture != null && depth > 0f) m.SetTexture("_Relief", Picture(picture + "_n"));
            if (slice >= 0) { Stacked(m); m.EnableKeyword("SLICED"); }
            return m;
        }
        New("Things", "Things");
        Solid("Block", "block", 1f, 1f, 0.55f); Solid("Deck", "deck", 1f, 1f, 0.6f); Solid("Tiles", "tiles", 1f, 1f, 0.7f); Solid("Timber", "timber", 1f, 1f, 0.35f); Solid("Concrete", "concrete", 1f, 1f, 0.6f); Solid("Corrugated", "corrugated", 1f, 1f, 0.35f);
        // Painted on: with the relief and the colour of what is under it
        Solid("Lettering", "block", 1f, 1f, 0.9f, world: 2.4f, shader: "Letters"); Solid("Stencil", null, 1f, 1f, 0.45f, world: 0.6f, slice: 5, shader: "Letters"); Solid("Letters", null, 1f, 1f, 0.2f, world: 1f, slice: 0, shader: "Letters");
        var floor = New("Floor", "Floor");
        floor.SetTexture("_Boards", Picture("boards")); floor.SetTexture("_BoardsRelief", Picture("boards_n")); floor.SetTexture("_Court", Picture("court"));
        New("Clear", "Pane"); New("Glow", "Glow"); New("Halo", "Halo");
        New("Net", "Net").SetVector("_Ropes", new Vector4(3.588f, 1.382f, 0.024f, 0f));
        var bars = New("Bars", "Net"); bars.SetVector("_Opening", new Vector4(0.142f, 0f, 0f, 0f)); bars.SetFloat("_Cord", 0.015f); bars.SetFloat("_Knots", 0f);
        // What is seen through the windows. Of all this the shaders sort: the sky, flakes, the glow of lamps, and then the panes
        foreach (var mat in new[] { "Snow", "Corrugated", "Concrete", "Block", "Timber" }) Solid("Outside-" + mat, mat.ToLowerInvariant(), 1f, 1f, 0f, shader: "Outside");
        var things = Solid("Outside-Things", null, 1f, 1f, 0f, shader: "Outside"); Stacked(things); things.EnableKeyword("STACK");
        var leaf = New("Outside-Leaf", "Outside"); leaf.SetTexture("_Color", Picture("leaf")); leaf.EnableKeyword("LEAF"); leaf.SetFloat("_Sides", 0f); leaf.renderQueue = 2450;
        Solid("Outside-Hill", "hills", 0f, 0f, 0f, own: true, shader: "Outside"); Solid("Outside-Small", "small", 1f, 0f, 0f, own: true, shader: "Outside"); Solid("Outside-Print", "print", 1f, 0f, 0f, own: true, shader: "Outside");
        New("Outside-Glow", "Glow"); New("Outside-Halo", "Halo").renderQueue = 2950; New("Outside-Sky", "Sky"); New("Outside-Flake", "Flakes"); New("Outside-Clear", "Pane");
        return made;
    }

    // ---- shapes ----

    /// <summary>Places on textures in sixteen bits, or in 32 where the builder found that these would not do.</summary>
    static VertexAttributeDescriptor[] Layout(bool wide) => new[]
    {
        new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3, 0), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4, 1),
        new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4, 1), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4, 1),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, wide ? VertexAttributeFormat.Float32 : VertexAttributeFormat.Float16, 2, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2, 2),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float16, 4, 3),
    };

    static Mesh Mesh(string name)
    {
        var (mesh, bytes) = Shape(Out + "hall/", name);
        int least = 0; for (int i = 1; i < shapes.Count; i++) if (shapes[i].bytes < shapes[least].bytes) least = i;
        var file = shapes[least].file; if (file) AssetDatabase.AddObjectToAsset(mesh, file); else file = Keep(mesh, $"shapes-{least + 1}.asset");
        shapes[least] = (file, shapes[least].bytes + bytes); return mesh;
    }

    /// <summary>The corners lie in four columns, as the builder wrote them, and only the graphics card gets them.</summary>
    internal static (Mesh mesh, long bytes) Shape(string from, string name)
    {
        var bytes = File.ReadAllBytes(from + name + ".mesh");
        int corners = BitConverter.ToInt32(bytes, 0), indices = BitConverter.ToInt32(bytes, 4); bool exact = BitConverter.ToInt32(bytes, 8) != 0;
        var mesh = new Mesh { name = Safe(name) };
        mesh.SetVertexBufferParams(corners, Layout(exact));
        int at = 12; foreach (var (column, size) in new[] { (0, 12), (1, 12), (2, exact ? 12 : 8), (3, 8) }) { mesh.SetVertexBufferData(bytes, at, 0, corners * size, column); at += corners * size; }
        bool wide = corners > 65535;
        mesh.SetIndexBufferParams(indices, wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
        if (wide) { var i = new uint[indices]; Buffer.BlockCopy(bytes, at, i, 0, indices * 4); mesh.SetIndexBufferData(i, 0, 0, indices); }
        else { var i = new ushort[indices]; for (int k = 0; k < indices; k++) i[k] = (ushort)BitConverter.ToInt32(bytes, at + k * 4); mesh.SetIndexBufferData(i, 0, 0, indices); }
        mesh.subMeshCount = 1;
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices));
        mesh.RecalculateBounds();
        // Cards get their size in the shader
        if (name.EndsWith("-Halo")) { var b = mesh.bounds; b.Expand(name.StartsWith("Outside") ? 9f : 6f); mesh.bounds = b; }
        // The sky goes along with whoever looks, and flakes fall and drift
        if (name.EndsWith("-Sky")) mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 4000f); if (name.EndsWith("-Flake")) { var b = mesh.bounds; b.Expand(new Vector3(2f, 4f, 24f)); mesh.bounds = b; }
        mesh.UploadMeshData(false); var settings = new SerializedObject(mesh); settings.FindProperty("m_IsReadable").boolValue = false; settings.ApplyModifiedPropertiesWithoutUndo();
        return (mesh, bytes.Length);
    }
}
