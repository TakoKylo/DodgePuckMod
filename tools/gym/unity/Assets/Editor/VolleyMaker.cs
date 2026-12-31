using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

/// <summary>
/// Turns what the builder's "volley" and "volleyball" wrote (gym\out\volley) into volley.bundle: the court that is put up in the hall,
/// its floor and its ball. What is made of the hall's own materials comes without any: the mod gives it those of the gym that is up.
/// Run by unity.sh, like Gym.
/// </summary>
public static class VolleyMaker
{
    const string Out = "../out/volley/", Home = "Assets/Gym/", Made = "Assets/Gym/Made/";

    [Serializable] class Part { public string name, mat, own; public int corners, triangles; public Vector3 pivot; }
    [Serializable] class Info { public Part[] parts; }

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
        var info = JsonUtility.FromJson<Info>(File.ReadAllText(Out + "set.json"));

        Material New(string name, string shader) => Gym.Keep(new Material(AssetDatabase.LoadAssetAtPath<Shader>(Home + shader + ".shader") ?? throw new Exception("no shader " + shader)) { name = name }, name + ".mat");
        var ball = New("Volleyball", "Ball");
        ball.SetTexture("_Skin", BallMaker.Cube(Out, "volleyball", "skin", 512, GraphicsFormat.R8G8B8A8_SRGB, best)); ball.SetTexture("_Relief", BallMaker.Cube(Out, "volleyball", "relief", 1024, GraphicsFormat.R8G8B8A8_UNorm, best)); ball.SetFloat("_BackLine", 0f);
        var spot = New("Volleyball Spot", "BallSpot"); spot.SetVector("_Tone", new Vector4(0.86f, 0.88f, 0.92f, 0f));
        var floor = New("Volleyball Floor", "VolleyFloor");
        var net = New("Volleyball Net", "VolleyNet");
        var netting = New("Volleyball Netting", "Net"); netting.SetVector("_Opening", new Vector4(0.14f, 0.14f, 0f, 0f)); netting.SetFloat("_Cord", 0.0042f); netting.SetVector("_Ropes", new Vector4(6.045f, 10.28f, 0.014f, 0f));
        Debug.Log($"GYM volleyball's materials after {watch.Elapsed.TotalSeconds:0.0} s");

        var root = new GameObject("Volleyball Set"); var own = new Dictionary<string, Transform>(); Transform beside = Gym.Child(root.transform, "Beside", Vector3.zero), banners = Gym.Child(root.transform, "Banners", Vector3.zero); Mesh shapes = null; long bytes = 0;
        foreach (var part in info.parts)
        {
            bool thing = part.own.StartsWith("Near ") || part.own.StartsWith("Far ");
            if (!own.TryGetValue(part.own, out var under)) own[part.own] = under = Gym.Child(!thing ? root.transform : part.own.Contains(" banner ") ? banners : beside, part.own, part.pivot);
            var (mesh, size) = Gym.Shape(Out, part.name); bytes += size; if (shapes) AssetDatabase.AddObjectToAsset(mesh, shapes); else shapes = Gym.Keep(mesh, "volley-shapes.asset");
            // The net swings
            if (part.own == "Net" && part.mat == "Net") { var b = mesh.bounds; b.Expand(new Vector3(0f, 0f, 1.5f)); mesh.bounds = b; }
            Gym.Piece(under, Gym.Named(part.mat), mesh, part.mat != "Net" ? null : part.own == "Net" ? net : netting);
        }
        var (groups, fine, rough) = Gym.Levels(own);
        PrefabUtility.SaveAsPrefabAsset(root, Made + "Volley.prefab"); UnityEngine.Object.DestroyImmediate(root); AssetDatabase.SaveAssets();
        Debug.Log($"GYM volleyball prefab after {watch.Elapsed.TotalSeconds:0.0} s: {info.parts.Length} meshes, {info.parts.Sum(p => p.triangles) / 1000}k triangles, {bytes / 1e6:0.0} MB, of these {fine:0}k close by and {rough:0}k from afar in {groups} groups");

        Directory.CreateDirectory("Build");
        var what = new[] { "Volley.prefab", "Volleyball.mat", "Volleyball Spot.mat", "Volleyball Floor.mat" }.Select(f => Made + f).ToArray();
        var bundle = BuildPipeline.BuildAssetBundles("Build", new[] { new AssetBundleBuild { assetBundleName = "volley.bundle", assetNames = what } }, (best ? BuildAssetBundleOptions.None : BuildAssetBundleOptions.ChunkBasedCompression) | BuildAssetBundleOptions.StrictMode, BuildTarget.StandaloneWindows64);
        bool broken = !Gym.Shaders();
        Debug.Log($"GYM {(bundle && !broken ? "built" : "FAILED")}, {(bundle ? new FileInfo("Build/volley.bundle").Length / 1e6 : 0):0.0} MB, after {watch.Elapsed.TotalSeconds:0.0} s");
        if (!bundle || broken) EditorApplication.Exit(1);
    }

    /// <summary>
    /// If two versions of a shader come out the same for the graphics card. For moving code around: Floor.shader against a copy of the
    /// old one, "Before.shader" next to it (with another name inside).
    /// </summary>
    public static void Same()
    {
        var a = Code("Floor.shader"); var b = Code("Before.shader"); bool same = a.Length == b.Length && a.Zip(b, (x, y) => x.SequenceEqual(y)).All(x => x);
        Debug.Log($"GYM {(same ? "built the same" : "FAILED, not the same")}: {string.Join(" ", a.Select(x => x.Length))} and {string.Join(" ", b.Select(x => x.Length))} bytes");
    }

    static byte[][] Code(string file)
    {
        var shader = AssetDatabase.LoadAssetAtPath<Shader>(Home + file); var pass = ShaderUtil.GetShaderData(shader).GetSubshader(0).GetPass(0);
        return new[] { new string[0], new[] { "_MAIN_LIGHT_SHADOWS" }, new[] { "_MAIN_LIGHT_SHADOWS_CASCADE" } }.SelectMany(k => new[] { UnityEditor.Rendering.ShaderType.Vertex, UnityEditor.Rendering.ShaderType.Fragment }.Select(t =>
        {
            var made = pass.CompileVariant(t, k, UnityEditor.Rendering.ShaderCompilerPlatform.D3D, BuildTarget.StandaloneWindows64); if (!made.Success) Debug.Log("GYM FAILED " + string.Join("; ", made.Messages.Select(m => m.message))); return made.ShaderData ?? new byte[0];
        })).ToArray();
    }
}
