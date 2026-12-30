using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>Puts the gym in place of the hockey arena while dodgeball is on, and the arena back after.</summary>
    internal static class CourtView
    {
        // Parts of the level the gym replaces. Everything else in it stays.
        private static readonly string[] Replaced = new[] { "Rink/rink", "Rink/Decals", "Hangar/hangar", "Hangar/Christmas Lights", "Hangar/Christmas Snow", "Banners" }
            .Concat(Enumerable.Range(1, 10).Select(i => $"Spectator Booth {i}/spectator_booth")).ToArray();     // the crowd in them stays
        private const string Lamps = "Light Row";    // ...except for these

        private static readonly List<Renderer> hidden = new List<Renderer>();
        private static readonly List<GameObject> putAway = new List<GameObject>();
        private static readonly List<Object> owned = new List<Object>();
        private static Level level;
        private static GameObject gym;          // all that hangs in the level: the gym, before that only the lines
        private static GameObject lines;
        private static GameObject closing;
        private static Mesh taken, edge;
        private static Court shown;

        /// <summary>What is in play at this moment.</summary>
        public static Area AreaNow { get; private set; } = new Court().AreaAt(0f);

        public static void Show(Level now, Court court)
        {
            bool moved = shown.BackLine != court.BackLine;
            shown = court;
            if (gym && level == now)
            {
                if (!moved) return;
                Gym.Paint(court);
                if (lines) PutLines();
                return;
            }
            Hide();
            level = now;
            gym = new GameObject("Dodgeball Gym");
            gym.transform.SetParent(level.transform, false);
            PutLines();
            Gym.Measure();
            PrepareClosing();
            Runner.Run(Raise(gym));
        }

        /// <summary>It takes a moment to load the gym. Until then the arena stays, with the lines on its ice.</summary>
        private static IEnumerator Raise(GameObject here)
        {
            var watch = Stopwatch.StartNew();
            yield return Gym.Load();
            if (!here || here != gym) yield break;     // called off
            long loaded = watch.ElapsedMilliseconds;
            if (!Gym.PutUp(gym.transform, shown))
            {
                Log.Warn("only the lines are up, on the ice");
                yield break;
            }
            Object.Destroy(lines);
            lines = null;
            HideArena();
            Log.Info($"gym up after {watch.ElapsedMilliseconds} ms, {loaded} of them to load it, {hidden.Count + putAway.Count} parts of the arena hidden");
        }

        private static void PutLines()
        {
            if (lines) Object.Destroy(lines);
            lines = Look.Place(gym.transform, "Lines", Own(Gym.Lines(shown).ToMesh("Dodgeball Lines")), Look.Baked).gameObject;
        }

        private static void HideArena()
        {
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
                    // What the game has joined into one mesh stays as large as it is when Competitive Adjustments resizes
                    // the arena. So that mod draws it itself, hidden or not, unless its object is off.
                    if (renderer.isPartOfStaticBatch && renderer.gameObject.activeSelf)
                    {
                        renderer.gameObject.SetActive(false);
                        putAway.Add(renderer.gameObject);
                        continue;
                    }
                    renderer.forceRenderingOff = true;
                    hidden.Add(renderer);
                }
            }
        }

        public static void Hide()
        {
            level = null;
            if (gym)
            {
                gym.SetActive(false);   // it is only gone at the end of the frame
                Object.Destroy(gym);
            }
            gym = lines = closing = null;
            foreach (var renderer in hidden)
                if (renderer) renderer.forceRenderingOff = false;
            hidden.Clear();
            foreach (var part in putAway)
                if (part) part.SetActive(true);
            putAway.Clear();
            foreach (var thing in owned) Object.Destroy(thing);
            owned.Clear();
            Gym.TakeDown();
        }

        /// <summary>Closes the court in during sudden death.</summary>
        public static void Tick()
        {
            if (!gym) return;
            Gym.Measure();
            Gym.Tick();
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
