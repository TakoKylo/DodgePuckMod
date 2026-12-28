using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dodgeball
{
    /// <summary>Materials and meshes. Every colour is in the vertices, so few materials are needed.</summary>
    internal static class Look
    {
        /// <summary>The colour of the balls, for where only a dot stands for one.</summary>
        public static readonly Color Rubber = new Color(0.8f, 0.24f, 0.2f);

        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();

        // By name: a net4.8 project can't compile against its assembly, which needs a newer .NET Standard.
        private static readonly System.Func<Texture2D, byte[], bool> Decode = AccessTools.MethodDelegate<System.Func<Texture2D, byte[], bool>>(
            AccessTools.Method("UnityEngine.ImageConversion:LoadImage", new[] { typeof(Texture2D), typeof(byte[]) }));

        /// <summary>Shown as it is: the light is already in the colours.</summary>
        public static Material Baked => Get("baked", "Universal Render Pipeline/Particles/Unlit", "Sprites/Default");

        /// <summary>Lit by the game, and takes shadows.</summary>
        public static Material Lit => Get("lit", "Universal Render Pipeline/Particles/Lit", "Universal Render Pipeline/Particles/Unlit", "Sprites/Default");

        /// <summary>See-through and unlit: trails, window panes, the closing court.</summary>
        public static Material Clear => Get("clear", "Sprites/Default", "Universal Render Pipeline/Particles/Unlit");

        /// <summary>Lit, with a picture from the mod's textures folder that the colours tint.</summary>
        public static Material Picture(string file)
        {
            if (materials.TryGetValue(file, out var material) && material) return material;
            var picture = Load(file);
            if (!Lit || !picture) return Lit;
            material = new Material(Lit) { name = "Dodgeball " + file, mainTexture = picture, hideFlags = HideFlags.HideAndDontSave };
            return materials[file] = material;
        }

        private static Texture2D Load(string file)
        {
            string path = Plugin.File("textures", file);
            if (!File.Exists(path))
            {
                Log.Warn("no picture at " + path);
                return null;
            }
            var picture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
            {
                name = "Dodgeball " + file, hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 12,
            };
            Decode(picture, File.ReadAllBytes(path));
            // A quarter of the memory or less, for what are only colours.
            if (picture.width % 4 == 0 && picture.height % 4 == 0) picture.Compress(true);
            picture.Apply(false, true);
            return picture;
        }

        private static Material Get(string name, params string[] shaders)
        {
            if (materials.TryGetValue(name, out var material) && material) return material;
            foreach (var candidate in shaders)
            {
                var shader = Shader.Find(candidate);
                if (!shader) continue;
                if (candidate != shaders[0]) Log.Warn($"the game has no \"{shaders[0]}\", using \"{candidate}\"");
                material = new Material(shader) { name = "Dodgeball " + name, hideFlags = HideFlags.HideAndDontSave };
                material.SetFloat("_Smoothness", 0.22f);
                material.SetFloat("_Metallic", 0f);
                return materials[name] = material;
            }
            Log.Error("no usable shader for " + name);
            return null;
        }

        public static Mesh ToMesh(this Solid solid, string name)
        {
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(solid.Vertices);
            mesh.SetNormals(solid.Normals);
            mesh.SetColors(solid.Colors);
            if (solid.Uvs.Count > 0) mesh.SetUVs(0, solid.Uvs);
            mesh.SetTriangles(solid.Triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static MeshRenderer Place(Transform parent, string name, Mesh mesh, Material material, int layer = 0)
        {
            var piece = new GameObject(name) { layer = layer };
            piece.transform.SetParent(parent, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        public static void Clean()
        {
            foreach (var material in materials.Values)
            {
                if (material && material.mainTexture) Object.Destroy(material.mainTexture);
                Object.Destroy(material);
            }
            materials.Clear();
        }
    }
}
