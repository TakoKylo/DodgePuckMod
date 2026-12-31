using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

/// <summary>Turns what the builder's "ball" wrote (gym\out\ball) into ball.bundle. Run by unity.sh, like Gym.</summary>
public static class BallMaker
{
    const string Out = "../out/ball/", Home = "Assets/Gym/", Made = "Assets/Gym/Made/";

    static bool best;

    public static void Quick() { best = false; All(); }
    public static void Build() { best = true; All(); }

    static void All()
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Vulkan });
        Directory.CreateDirectory(Made);

        var skin = Cube(Out, "ball", "skin", 512, GraphicsFormat.R8G8B8A8_SRGB, best);
        var relief = Cube(Out, "ball", "relief", 1024, GraphicsFormat.R8G8B8A8_UNorm, best);
        Debug.Log($"GYM ball's maps after {watch.Elapsed.TotalSeconds:0.0} s: {skin.format} {skin.isDataSRGB}, {relief.format} {relief.isDataSRGB}");

        const string ink = Home + "Textures/ball_ink.png";
        File.Copy(Out + "ink.png", ink, true);
        AssetDatabase.ImportAsset(ink);
        var importer = (TextureImporter)AssetImporter.GetAtPath(ink);
        importer.sRGBTexture = false; importer.alphaSource = TextureImporterAlphaSource.None; importer.mipmapEnabled = true; importer.filterMode = FilterMode.Trilinear; importer.anisoLevel = 8; importer.wrapMode = TextureWrapMode.Clamp;
        var settings = importer.GetPlatformTextureSettings("Standalone"); settings.overridden = true; settings.format = TextureImporterFormat.BC4; settings.maxTextureSize = 512; importer.SetPlatformTextureSettings(settings);
        importer.SaveAndReimport();

        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Home + "Ball.shader");
        var material = new Material(shader) { name = "Ball" };
        material.SetTexture("_Skin", skin); material.SetTexture("_Relief", relief); material.SetTexture("_Ink", AssetDatabase.LoadAssetAtPath<Texture2D>(ink));
        Keep(material, "Ball.mat");

        var ball = new GameObject("Ball");
        ball.AddComponent<MeshFilter>().sharedMesh = Round(20);
        var renderer = ball.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;

        // The spot under it: a child, as it belongs on another layer than the ball
        var spotShader = AssetDatabase.LoadAssetAtPath<Shader>(Home + "BallSpot.shader");
        var spot = new GameObject("Spot");
        spot.transform.SetParent(ball.transform, false);
        spot.AddComponent<MeshFilter>().sharedMesh = Disc(40);
        var under = spot.AddComponent<MeshRenderer>();
        under.sharedMaterial = Keep(new Material(spotShader) { name = "Ball Spot" }, "BallSpot.mat");
        under.shadowCastingMode = ShadowCastingMode.Off;
        under.lightProbeUsage = LightProbeUsage.Off;
        under.reflectionProbeUsage = ReflectionProbeUsage.Off;
        under.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        PrefabUtility.SaveAsPrefabAsset(ball, Made + "Ball.prefab");
        UnityEngine.Object.DestroyImmediate(ball);
        AssetDatabase.SaveAssets();

        Directory.CreateDirectory("Build");
        var bundle = BuildPipeline.BuildAssetBundles("Build", new[] { new AssetBundleBuild { assetBundleName = "ball.bundle", assetNames = new[] { Made + "Ball.prefab" } } },
            BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneWindows64);
        bool broken = !shader || ShaderUtil.ShaderHasError(shader) || !spotShader || ShaderUtil.ShaderHasError(spotShader);
        Debug.Log($"GYM {(bundle && !broken ? "built" : "FAILED")}, {(bundle ? new FileInfo("Build/ball.bundle").Length / 1e6 : 0):0.0} MB, after {watch.Elapsed.TotalSeconds:0.0} s");
        if (!bundle || broken) EditorApplication.Exit(1);
    }

    static T Keep<T>(T thing, string file) where T : UnityEngine.Object
    {
        if (AssetDatabase.LoadAssetAtPath<T>(Made + file)) AssetDatabase.DeleteAsset(Made + file);
        AssetDatabase.CreateAsset(thing, Made + file);
        return thing;
    }

    /// <summary>With the smaller sizes as the builder made them: the skin's know how rough the ribs look from afar.</summary>
    internal static Cubemap Cube(string from, string ball, string name, int size, GraphicsFormat format, bool best)
    {
        var bytes = File.ReadAllBytes(from + name + ".bin");
        var cube = new Cubemap(size, format, TextureCreationFlags.MipChain) { name = ball + " " + name };
        int at = 0;
        for (int mip = 0, n = size; n > 0; mip++, n /= 2)
            for (int face = 0; face < 6; face++, at += n * n * 4) cube.SetPixelData(bytes, mip, (CubemapFace)face, at);
        if (at != bytes.Length) throw new Exception($"{name}: {bytes.Length} bytes, expected {at}");
        cube.Apply(false, false);
        EditorUtility.CompressCubemapTexture(cube, TextureFormat.BC7, best ? TextureCompressionQuality.Best : TextureCompressionQuality.Fast);
        cube.filterMode = FilterMode.Trilinear; cube.anisoLevel = 6;
        cube.Apply(false, true);
        return Keep(cube, ball + "_" + name + ".asset");
    }

    /// <summary>Flat, of radius 1. Its bounds are a ball's, a little larger: the shader lays it on the floor below.</summary>
    static Mesh Disc(int sides)
    {
        var corners = new Vector3[sides + 1]; var triangles = new int[sides * 3];
        for (int i = 0; i < sides; i++)
        {
            float a = i * 2f * Mathf.PI / sides;
            corners[i + 1] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            triangles[i * 3] = 0; triangles[i * 3 + 1] = (i + 1) % sides + 1; triangles[i * 3 + 2] = i + 1;
        }
        var mesh = new Mesh { name = "Ball Spot", vertices = corners, triangles = triangles, bounds = new Bounds(Vector3.zero, Vector3.one * 12f) };
        mesh.UploadMeshData(false);
        return Keep(mesh, "BallSpot.mesh.asset");
    }

    /// <summary>A ball of radius 1 from the six sides of a cube, in even steps.</summary>
    static Mesh Round(int cells)
    {
        int row = cells + 1; var corners = new Vector3[6 * row * row]; var triangles = new int[6 * cells * cells * 6]; int t = 0;
        float Step(int i) => Mathf.Tan((i / (float)cells - 0.5f) * Mathf.PI / 2f);
        for (int side = 0; side < 6; side++)
        {
            Vector3 n = Vector3.zero, u = Vector3.zero; n[side / 2] = side % 2 == 0 ? 1f : -1f; u[(side / 2 + 1) % 3] = 1f; var v = Vector3.Cross(n, u);
            for (int j = 0; j < row; j++) for (int i = 0; i < row; i++) corners[(side * row + j) * row + i] = (n + u * Step(i) + v * Step(j)).normalized;
            for (int j = 0; j < cells; j++) for (int i = 0; i < cells; i++)
            {
                int a = (side * row + j) * row + i;
                foreach (int k in new[] { a, a + 1, a + row + 1, a, a + row + 1, a + row }) triangles[t++] = k;
            }
        }
        // Seen from outside
        var (p, q, r) = (corners[triangles[0]], corners[triangles[1]], corners[triangles[2]]);
        if (Vector3.Dot(Vector3.Cross(q - p, r - p), p) < 0f) Array.Reverse(triangles);
        var mesh = new Mesh { name = "Ball", vertices = corners, normals = corners, triangles = triangles };
        mesh.RecalculateBounds();
        mesh.UploadMeshData(false);
        return Keep(mesh, "Ball.mesh.asset");
    }
}
