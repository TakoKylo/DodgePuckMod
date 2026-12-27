using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dodgeball
{
    /// <summary>Puts the gym in place of the hockey arena while dodgeball is on, and the arena back after.</summary>
    internal static class CourtView
    {
        // Parts of the level the gym replaces. Everything else in it stays.
        private static readonly string[] Replaced = { "Rink/rink", "Rink/Decals", "Hangar/hangar", "Hangar/Christmas Lights", "Hangar/Christmas Snow", "Banners" };
        private const string Lamps = "Light Row";

        private static readonly List<Renderer> hidden = new List<Renderer>();
        private static readonly List<Object> owned = new List<Object>();
        private static GameObject gym;
        private static Transform[] closing;
        private static Court shown;
        private static float secondsLeft;
        private static int lastTick;

        /// <summary>How far each team may go back at this moment.</summary>
        public static float BackLineNow { get; private set; }

        public static void Show(Level level, Court court)
        {
            bool fits = gym && shown.BackLine == court.BackLine;
            shown = court;
            if (fits) return;
            Hide();
            var watch = Stopwatch.StartNew();
            foreach (var path in Replaced)
            {
                var part = level.transform.Find(path);
                if (!part)
                {
                    Log.Warn($"the arena has no \"{path}\" to hide");
                    continue;
                }
                foreach (var renderer in part.GetComponentsInChildren<Renderer>(true))
                {
                    if (renderer.forceRenderingOff || renderer.name.StartsWith(Lamps)) continue;
                    renderer.forceRenderingOff = true;
                    hidden.Add(renderer);
                }
            }

            gym = new GameObject("Dodgeball Gym");
            gym.transform.SetParent(level.transform, false);
            Look.Place(gym.transform, "Hall", Own(Gym.Hall().ToMesh("Dodgeball Hall")), Look.Baked);
            LightEvenly(Look.Place(gym.transform, "Planks", Own(Gym.Planks(court).ToMesh("Dodgeball Planks")), Look.Picture("wood.jpg")));
            LightEvenly(Look.Place(gym.transform, "Lines", Own(Gym.Lines(court).ToMesh("Dodgeball Lines")), Look.Lit));
            LightEvenly(Look.Place(gym.transform, "Signs", Own(Gym.Signs(court).ToMesh("Dodgeball Signs")), Look.Picture("caution.jpg")));
            HangNets();
            closing = new[] { ClosingLine(PlayerTeam.Blue), ClosingLine(PlayerTeam.Red) };
            Log.Info($"gym up in {watch.ElapsedMilliseconds} ms, {hidden.Count} parts of the arena hidden");
        }

        public static void Hide()
        {
            if (gym) Object.Destroy(gym);
            gym = null;
            closing = null;
            foreach (var renderer in hidden)
                if (renderer) renderer.forceRenderingOff = false;
            hidden.Clear();
            foreach (var thing in owned) Object.Destroy(thing);
            owned.Clear();
        }

        /// <summary>Moves the closing lines in sudden death.</summary>
        public static void Tick()
        {
            if (!gym) return;
            var game = GlobalStateManager.GameState;
            bool on = game.Phase == GamePhase.Play && game.IsOvertime;
            if (game.Tick != lastTick || !on)
            {
                lastTick = game.Tick;
                secondsLeft = game.Tick;
            }
            // The clock only comes in whole seconds.
            else secondsLeft = Mathf.Max(game.Tick - 1f, secondsLeft - Time.deltaTime);
            float line = BackLineNow = shown.BackLineAt(on, secondsLeft);
            for (int i = 0; i < closing.Length; i++)
            {
                var zone = closing[i];
                if (zone.gameObject.activeSelf != on) zone.gameObject.SetActive(on);
                if (!on) continue;
                int side = i == 0 ? 1 : -1;
                zone.localPosition = new Vector3(0f, 0f, side * line);
                zone.GetChild(0).localScale = new Vector3(1f, 1f, side * Mathf.Max(0.01f, shown.BackLine - line));
            }
        }

        private static T Own<T>(T thing) where T : Object
        {
            owned.Add(thing);
            return thing;
        }

        /// <summary>
        /// The floor's light is in its colours. The game's only live light on it is a weak sun, there for
        /// the shadows, so the rest is evened out to bring open floor back to the colours it was given.
        /// </summary>
        private static void LightEvenly(MeshRenderer floor)
        {
            const float ambient = 0.68f;
            var probe = new SphericalHarmonicsL2();
            probe.AddAmbientLight(new Color(ambient, ambient, ambient));
            var block = new MaterialPropertyBlock();
            block.CopySHCoefficientArraysFrom(new[] { probe });
            floor.lightProbeUsage = LightProbeUsage.CustomProvided;
            floor.reflectionProbeUsage = ReflectionProbeUsage.Off;
            floor.SetPropertyBlock(block);
        }

        // ---- the nets along the sides ----

        private static void HangNets()
        {
            const float mesh = 0.24f;    // one opening in the net
            const int texels = 32;
            var texture = Own(new Texture2D(texels, texels, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 });
            var pixels = new Color32[texels * texels];
            for (int y = 0; y < texels; y++)
            for (int x = 0; x < texels; x++)
                pixels[y * texels + x] = new Color32(62, 64, 70, (byte)(x < 2 || y < 2 ? 140 : 0));
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            var material = Own(new Material(Look.Clear) { mainTexture = texture });

            float height = Gym.NetTopY - Gym.SideWallY, length = 2f * Court.HalfLength;
            foreach (int side in new[] { 1, -1 })
            {
                float x = side * (Court.HalfWidth + 0.13f);
                var net = Own(new Mesh { name = "Dodgeball Net" });
                net.vertices = new[]
                {
                    new Vector3(x, Gym.SideWallY, -length / 2f), new Vector3(x, Gym.SideWallY, length / 2f),
                    new Vector3(x, Gym.NetTopY, length / 2f), new Vector3(x, Gym.NetTopY, -length / 2f),
                };
                net.uv = new[] { new Vector2(0f, 0f), new Vector2(length / mesh, 0f), new Vector2(length / mesh, height / mesh), new Vector2(0f, height / mesh) };
                net.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                net.triangles = new[] { 0, 1, 2, 0, 2, 3 };     // the material draws both sides
                net.RecalculateNormals();
                net.RecalculateBounds();
                Look.Place(gym.transform, "Net", net, material);
            }
        }

        // ---- sudden death ----

        /// <summary>A bright line, with the ground it has already taken shaded behind it.</summary>
        private static Transform ClosingLine(PlayerTeam team)
        {
            var root = new GameObject("Closing Line " + team).transform;
            root.SetParent(gym.transform, false);
            const float y = 0.05f;
            var taken = new Solid { Cell = 100f };
            var shade = PlayerUtils.GetTeamColor(team).linear;     // vertex colours are used as they are
            shade.a = 0.38f;
            taken.Paint(shade, y, -Court.HalfWidth, 0f, Court.HalfWidth, 1f);
            Look.Place(root, "Taken", Own(taken.ToMesh("Dodgeball Taken")), Look.Clear);
            var line = new Solid { Cell = 100f };
            line.Paint(new Color(1f, 0.83f, 0.25f, 1f), y + 0.01f, -Court.HalfWidth, -0.14f, Court.HalfWidth, 0.14f);
            Look.Place(root, "Line", Own(line.ToMesh("Dodgeball Closing Line")), Look.Clear);
            root.gameObject.SetActive(false);
            return root;
        }
    }
}
