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
        private static readonly string[] Replaced = { "Rink/rink", "Rink/Decals", "Hangar/hangar", "Hangar/Christmas Lights", "Banners" };
        private const string Lamps = "Light Row";    // ...except for these

        private static readonly List<Renderer> hidden = new List<Renderer>();
        private static readonly List<Object> owned = new List<Object>();
        private static GameObject gym;
        private static GameObject closing;
        private static Mesh taken, edge;
        private static Court shown;

        /// <summary>What is in play at this moment.</summary>
        public static Area AreaNow { get; private set; } = new Court().AreaAt(0f);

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
            Look.Place(gym.transform, "Window Panes", Own(Gym.WindowPanes().ToMesh("Dodgeball Window Panes")), Look.Clear);
            HangNets();
            PrepareClosing();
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

        /// <summary>Closes the court in during sudden death.</summary>
        public static void Tick()
        {
            if (!gym) return;
            var game = GlobalStateManager.GameState;
            bool on = game.Phase == GamePhase.Play && game.IsOvertime;
            var area = Wire.State.AreaNow(on);
            bool moved = area.Side != AreaNow.Side || area.Back != AreaNow.Back;
            AreaNow = area;
            if (closing.activeSelf != on) closing.SetActive(on);
            else if (!moved) return;
            if (on) PaintClosing();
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
                float x = side * (Court.HalfWidth + Gym.NetBack);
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

        private const float TakenY = 0.05f, LineY = 0.06f, LineWidth = 0.28f;
        private static readonly Color LineColor = new Color(1f, 0.83f, 0.25f, 1f);

        private static readonly List<Vector3> corners = new List<Vector3>();
        private static readonly List<Color> colors = new List<Color>();
        private static readonly List<int> triangles = new List<int>();

        private static void PrepareClosing()
        {
            closing = new GameObject("Closing");
            closing.transform.SetParent(gym.transform, false);
            taken = Own(new Mesh { name = "Dodgeball Taken" });
            edge = Own(new Mesh { name = "Dodgeball Edge" });
            taken.MarkDynamic();
            edge.MarkDynamic();
            Look.Place(closing.transform, "Taken", taken, Look.Clear);
            Look.Place(closing.transform, "Edge", edge, Look.Clear);
            closing.SetActive(false);
        }

        /// <summary>A bright line around what is in play, and the ground it has already taken shaded in the colour of each half.</summary>
        private static void PaintClosing()
        {
            Color blue = Shade(PlayerTeam.Blue), red = Shade(PlayerTeam.Red);
            var now = AreaNow.Outline();
            var before = shown.AreaAt(0f).Outline();
            var beyond = AreaNow.Outline(LineWidth);

            for (int i = 0; i + 1 < now.Count; i++) Strip(now, before, i, TakenY, now[i].y + now[i + 1].y > 0f ? blue : red);
            Fill(taken);

            for (int i = 0; i + 1 < now.Count; i++)
            {
                // The sides have none until they leave the walls.
                bool wall = AreaNow.Side >= Court.HalfWidth && Mathf.Abs(now[i].x) >= Court.HalfWidth && now[i].x == now[i + 1].x;
                if (!wall) Strip(now, beyond, i, LineY, LineColor);
            }
            Fill(edge);
        }

        private static void Strip(List<Vector2> inner, List<Vector2> outer, int i, float y, Color color)
        {
            int first = corners.Count;
            foreach (var p in new[] { inner[i], outer[i], outer[i + 1], inner[i + 1] })
            {
                corners.Add(new Vector3(p.x, y, p.y));
                colors.Add(color);
            }
            triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });    // the material draws both sides
        }

        private static void Fill(Mesh mesh)
        {
            mesh.Clear();
            mesh.SetVertices(corners);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            corners.Clear();
            colors.Clear();
            triangles.Clear();
        }

        private static Color Shade(PlayerTeam team)
        {
            var shade = PlayerUtils.GetTeamColor(team).linear;     // vertex colours are used as they are
            shade.a = 0.38f;
            return shade;
        }
    }
}
