using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Turns what the builder wrote (gym\out) into one asset bundle. Run by unity.ps1.</summary>
public static class Gym
{
    const string Out = "../out/", Home = "Assets/Gym/", Made = "Assets/Gym/Made/";

    [Serializable] class Part { public string name; public int corners, triangles; }
    [Serializable] class Clock { public float x, y, z, nx, ny, nz, radius, light; }
    [Serializable] class Info { public int lightWidth, lightHeight; public Part[] parts; public Clock[] clocks; }

    static Info info;
    static bool best;

    /// <summary>For trying things out: quicker, coarser compression.</summary>
    public static void Quick() { best = false; All(); }

    /// <summary>For what goes out.</summary>
    public static void Build() { best = true; All(); }

    static void All()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Vulkan });
        Directory.CreateDirectory(Made); Directory.CreateDirectory(Home + "Textures");
        info = JsonUtility.FromJson<Info>(File.ReadAllText(Out + "hall/gym.json"));

        Textures();
        Debug.Log($"GYM textures after {watch.Elapsed.TotalSeconds:0.0} s");
        var light = Raw("light", info.lightWidth, info.lightHeight, TextureFormat.RGBAHalf, TextureFormat.BC6H);
        var toward = Raw("toward", info.lightWidth, info.lightHeight, TextureFormat.RGBA32, TextureFormat.BC7);
        var mirror = Cube();
        Debug.Log($"GYM light after {watch.Elapsed.TotalSeconds:0.0} s");

        var root = new GameObject("Dodgeball Gym");
        var materials = Materials(light, toward, mirror);
        foreach (var part in info.parts)
        {
            var mesh = Mesh(part.name);
            var piece = new GameObject(part.name);
            piece.transform.SetParent(root.transform, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            Dress(piece.AddComponent<MeshRenderer>(), materials[part.name]);
        }
        var hand = Hand();
        for (int i = 0; i < info.clocks.Length; i++)
        {
            var c = info.clocks[i];
            var clock = new GameObject("Clock");
            clock.transform.SetParent(root.transform, false);
            clock.transform.localPosition = new Vector3(c.x, c.y, c.z);
            // Looking at the wall: x to the right, so that a turn by minus an angle around z goes clockwise
            clock.transform.localRotation = Quaternion.LookRotation(-new Vector3(c.nx, c.ny, c.nz), Vector3.up);
            foreach (var (name, length, width, lift) in new[] { ("Hour", 0.52f, 0.075f, 0.004f), ("Minute", 0.8f, 0.05f, 0.007f) })
            {
                var piece = new GameObject(name);
                piece.transform.SetParent(clock.transform, false);
                piece.transform.localPosition = new Vector3(0f, 0f, -lift);
                piece.transform.localScale = new Vector3(c.radius * width, c.radius * length, 1f);
                piece.AddComponent<MeshFilter>().sharedMesh = hand;
                Dress(piece.AddComponent<MeshRenderer>(), materials["Paint"]);
            }
        }
        PrefabUtility.SaveAsPrefabAsset(root, Made + "Gym.prefab");
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log($"GYM prefab after {watch.Elapsed.TotalSeconds:0.0} s");

        Directory.CreateDirectory("Build");
        var bundle = BuildPipeline.BuildAssetBundles("Build", new[] { new AssetBundleBuild { assetBundleName = "gym.bundle", assetNames = new[] { Made + "Gym.prefab" } } },
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneWindows64);
        bool broken = new[] { "Surface", "Floor", "Letters", "Glass", "Net" }.Any(n => { var s = AssetDatabase.LoadAssetAtPath<Shader>(Home + n + ".shader"); return !s || ShaderUtil.ShaderHasError(s); });
        Debug.Log($"GYM {(bundle && !broken ? "built" : "FAILED")}, {(bundle ? new FileInfo("Build/gym.bundle").Length / 1e6 : 0):0.0} MB, after {watch.Elapsed.TotalSeconds:0.0} s");
        if (!bundle || broken) EditorApplication.Exit(1);
    }

    static void Dress(MeshRenderer renderer, Material material)
    {
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        renderer.allowOcclusionWhenDynamic = false;
    }

    // ---- pictures ----

    static readonly HashSet<string> Data = new HashSet<string> { "marks", "letters" };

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
        foreach (var path in changed) { var importer = Importer(path); Set(importer, true); importer.SaveAndReimport(); }
        Debug.Log("GYM pictures new: " + string.Join(" ", changed.Select(Path.GetFileNameWithoutExtension)));
    }

    static TextureImporter Importer(string path) => AssetImporter.GetAtPath(path) as TextureImporter;

    /// <summary>The settings of a picture. Without change: says if they were like this already.</summary>
    static bool Set(TextureImporter importer, bool change)
    {
        string name = Path.GetFileNameWithoutExtension(importer.assetPath);
        bool relief = name.EndsWith("_n"), data = relief || Data.Contains(name), clamp = name is "court" or "letters" or "print";
        var format = name == "letters" ? TextureImporterFormat.BC4 : TextureImporterFormat.BC7;
        var quality = best ? 100 : 0;
        var settings = importer.GetPlatformTextureSettings("Standalone");
        if (!change) return settings.overridden && settings.format == format && settings.compressionQuality >= quality && importer.sRGBTexture == !data;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = !data;
        importer.alphaSource = relief || name == "letters" ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = true;
        importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
        importer.filterMode = FilterMode.Trilinear;
        importer.anisoLevel = name is "boards" or "boards_n" or "court" ? 16 : name is "print" or "letters" or "marks" ? 4 : 8;
        importer.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
        importer.maxTextureSize = 4096;
        settings.overridden = true; settings.maxTextureSize = 4096; settings.format = format; settings.compressionQuality = quality;
        importer.SetPlatformTextureSettings(settings);
        return true;
    }

    static Texture2D Picture(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Home + "Textures/" + name + ".png") ?? throw new Exception("no picture " + name);

    static T Keep<T>(T thing, string file) where T : UnityEngine.Object
    {
        // The asset stays the same one, so that what uses it doesn't lose it.
        var had = AssetDatabase.LoadAssetAtPath<T>(Made + file);
        if (had) { AssetDatabase.DeleteAsset(Made + file); }
        AssetDatabase.CreateAsset(thing, Made + file);
        return thing;
    }

    static Texture2D Raw(string name, int width, int height, TextureFormat format, TextureFormat packed)
    {
        var texture = new Texture2D(width, height, format, false, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 1 };
        texture.SetPixelData(File.ReadAllBytes(Out + "hall/" + name + ".bin"), 0);
        texture.Apply(false, false);
        EditorUtility.CompressTexture(texture, packed, best ? TextureCompressionQuality.Best : TextureCompressionQuality.Fast);
        texture.Apply(false, true);
        return Keep(texture, name + ".asset");
    }

    static Cubemap Cube()
    {
        // From the game if there is a picture of it from there (the lab's Cube), else from the builder
        string file = File.Exists(Out + "cube.bin") ? Out + "cube.bin" : Out + "hall/cube.bin";
        const int n = 256;
        var bytes = File.ReadAllBytes(file);
        var cube = new Cubemap(n, TextureFormat.RGBAHalf, true) { name = "mirror" };
        for (int face = 0; face < 6; face++) cube.SetPixelData(bytes, 0, (CubemapFace)face, face * n * n * 8);
        cube.Apply(true, false);
        EditorUtility.CompressCubemapTexture(cube, TextureFormat.BC6H, best ? TextureCompressionQuality.Best : TextureCompressionQuality.Fast);
        cube.filterMode = FilterMode.Trilinear; cube.wrapMode = TextureWrapMode.Clamp;
        cube.Apply(false, true);
        Debug.Log("GYM mirror from " + file);
        return Keep(cube, "mirror.asset");
    }

    // ---- materials ----

    static Dictionary<string, Material> Materials(Texture2D light, Texture2D toward, Cubemap mirror)
    {
        var made = new Dictionary<string, Material>();
        Material New(string name, string shader)
        {
            var material = new Material(AssetDatabase.LoadAssetAtPath<Shader>(Home + shader + ".shader")) { name = name, enableInstancing = false };
            foreach (var (property, texture) in new (string, Texture)[] { ("_Light", light), ("_Toward", toward), ("_Mirror", mirror), ("_Marks", Picture("marks")) }) if (material.HasProperty(property)) material.SetTexture(property, texture);
            if (material.HasProperty("_LampPower")) material.SetFloat("_LampPower", 16f);
            made[name] = material;
            return material;
        }
        void Surface(string name, string color, string relief, float smooth, float depth, float grime, float world = 0f, bool picture = false)
        {
            var m = New(name, "Surface");
            m.SetTexture("_Color", Picture(color)); m.SetTexture("_Relief", Picture(relief));
            m.SetFloat("_Scale", picture ? 1f : 1f / 0.6f); m.SetFloat("_Smooth", smooth); m.SetFloat("_Depth", depth); m.SetFloat("_Grime", grime); m.SetFloat("_World", world);
            if (picture) { m.SetFloat("_Picture", 1f); m.EnableKeyword("PICTURE"); }
        }
        Surface("Block", "block", "block_n", 1f, 1f, 0.55f);
        Surface("Paint", "paint", "paint_n", 1f, 1f, 0.5f);
        Surface("Vinyl", "vinyl", "vinyl_n", 1.05f, 0.8f, 0.4f);
        Surface("Deck", "deck", "deck_n", 1f, 1f, 0.6f);
        Surface("Rubber", "rubber", "rubber_n", 1f, 1f, 0.7f);
        Surface("Timber", "timber", "timber_n", 1f, 1f, 0.35f);
        Surface("Print", "print", "paint_n", 0.45f, 0.5f, 0.25f, 0.6f, true);
        Surface("Cloth", "print", "cloth_n", 0.12f, 0.9f, 0.2f, 0.5f, true);
        Surface("Glow", "paint", "paint_n", 0f, 0f, 0f, 0f, true); made["Glow"].SetFloat("_Scale", 1f);
        foreach (var (name, color, relief, tile, smooth) in new[] { ("Lettering", "block", "block_n", 2.4f, 1f), ("Stencil", "vinyl", "vinyl_n", 0.6f, 1f) })
        {
            var m = New(name, "Letters");
            m.SetTexture("_Letters", Picture("letters")); m.SetTexture("_Color", Picture(color)); m.SetTexture("_Relief", Picture(relief));
            m.SetFloat("_Scale", 1f / 0.6f); m.SetFloat("_Smooth", smooth); m.SetFloat("_World", tile); m.SetFloat("_Grime", name == "Lettering" ? 0.9f : 0.45f);
        }
        var floor = New("Floor", "Floor");
        floor.SetTexture("_Boards", Picture("boards")); floor.SetTexture("_BoardsRelief", Picture("boards_n")); floor.SetTexture("_Court", Picture("court"));
        New("Panes", "Glass");      // Competitive Adjustments takes what has "glass" in its name for the rink's, and can make that higher
        New("Net", "Net").SetVector("_Ropes", new Vector4(3.588f, 1.382f, 0.024f, 0f));
        var bars = New("Bars", "Net"); bars.SetVector("_Opening", new Vector4(0.142f, 0f, 0f, 0f)); bars.SetFloat("_Cord", 0.015f); bars.SetFloat("_Knots", 0f);
        foreach (var name in made.Keys.ToArray()) made[name] = Keep(made[name], name + ".mat");
        return made;
    }

    // ---- shapes ----

    static readonly VertexAttributeDescriptor[] Layout =
    {
        new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 2),
        new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float16, 4),
    };
    const int Stride = 44;

    static Mesh Mesh(string name)
    {
        var bytes = File.ReadAllBytes(Out + "hall/" + name + ".mesh");
        int corners = BitConverter.ToInt32(bytes, 0), indices = BitConverter.ToInt32(bytes, 4);
        var mesh = new Mesh { name = name };
        mesh.SetVertexBufferParams(corners, Layout);
        mesh.SetVertexBufferData(bytes, 8, 0, corners * Stride);
        bool wide = corners > 65535;
        mesh.SetIndexBufferParams(indices, wide ? IndexFormat.UInt32 : IndexFormat.UInt16);
        if (wide) { var i = new uint[indices]; Buffer.BlockCopy(bytes, 8 + corners * Stride, i, 0, indices * 4); mesh.SetIndexBufferData(i, 0, 0, indices); }
        else { var i = new ushort[indices]; for (int k = 0; k < indices; k++) i[k] = (ushort)BitConverter.ToInt32(bytes, 8 + corners * Stride + k * 4); mesh.SetIndexBufferData(i, 0, 0, indices); }
        mesh.subMeshCount = 1;
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices));
        mesh.RecalculateBounds();
        mesh.UploadMeshData(false);
        return Keep(mesh, name + ".mesh.asset");
    }

    /// <summary>A clock's hand, 1 long and 1 wide, a little of it behind the middle.</summary>
    static Mesh Hand()
    {
        var mesh = new Mesh { name = "Hand" };
        mesh.vertices = new[] { new Vector3(-0.5f, -0.18f, 0f), new Vector3(-0.35f, 1f, 0f), new Vector3(0.35f, 1f, 0f), new Vector3(0.5f, -0.18f, 0f) };
        mesh.normals = Enumerable.Repeat(Vector3.back, 4).ToArray();
        mesh.tangents = Enumerable.Repeat(new Vector4(1f, 0f, 0f, 1f), 4).ToArray();
        mesh.colors = Enumerable.Repeat(new Color(0.12f, 0.12f, 0.14f, 0.5f), 4).ToArray();
        mesh.uv = new Vector2[4];
        mesh.SetUVs(1, Enumerable.Repeat(new Vector2(2f / info.lightWidth, 2f / info.lightHeight), 4).ToArray());
        float light = info.clocks.Length > 0 ? info.clocks.Average(c => c.light) : 0.6f;
        mesh.SetUVs(2, Enumerable.Repeat(new Vector4(light, light, light, 1f), 4).ToArray());
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        return Keep(mesh, "Hand.mesh.asset");
    }
}
