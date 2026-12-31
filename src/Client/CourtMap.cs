using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>
    /// The game's minimap with the dodgeball court on it: the walls, the lines, the circle and the goals
    /// instead of the hockey rink, with the ground that is out in the colour of each half, like the floor
    /// of the gym. In sudden death that grows, and the line it stops at next stands out.
    /// The players, the sticks and the balls on it are still the game's, and so are its settings.
    /// For volleyball it is zoomed in on that court (<see cref="VolleyMap"/>).
    /// </summary>
    internal static class CourtMap
    {
        private const float GoalZ = 40f, GoalHalf = 1.6f, GoalDepth = 1.3f;
        private const float RingSize = 24f;

        private static readonly Color White = new Color(0.95f, 0.95f, 0.92f, 0.9f);
        private static readonly Color Violet = new Color(0.75f, 0.45f, 1f);
        private static readonly Color Closing = new Color(1f, 0.83f, 0.25f);
        private static readonly Color Under = new Color(0f, 0f, 0f, 0.4f);      // behind every line, as there may be no floor
        private static readonly Color Wood = new Color(0.6f, 0.43f, 0.28f);

        private static readonly AccessTools.FieldRef<UIMinimap, VisualElement> Minimap = AccessTools.FieldRefAccess<UIMinimap, VisualElement>("minimap");
        private static readonly AccessTools.FieldRef<UIMinimap, VisualElement> Background = AccessTools.FieldRefAccess<UIMinimap, VisualElement>("background");
        private static readonly AccessTools.FieldRef<UIMinimap, VisualElement> Foreground = AccessTools.FieldRefAccess<UIMinimap, VisualElement>("foreground");

        private static UIMinimap map;
        private static float nextLook;
        private static VisualElement host, floor, lines, gone, edge, ring;
        private static VisualElement[] replaced;

        // What it shows now. The drawing goes by this too: Competitive Adjustments sets the map's own bounds back to the
        // rink's whenever a server sends its settings, and what is painted in that frame would stay that size.
        private static Area area;
        private static Vector3 corner;
        private static Bounds bounds;
        private static bool closing, blue;
        private static Game game;

        // What the game shows on it, while that is zoomed in on less.
        private static Bounds rink, zoom;
        private static bool zoomed;

        /// <summary>Where it is on the screen, when it is.</summary>
        public static Rect? OnScreen => host != null && map && map.IsVisible && host.worldBound.width > 0f ? host.worldBound : (Rect?)null;

        public static void Tick()
        {
            if (!Playing.Either)
            {
                Restore();
                return;
            }
            if (!map)
            {
                if (Time.unscaledTime < nextLook) return;
                nextLook = Time.unscaledTime + 1f;
                map = Object.FindAnyObjectByType<UIMinimap>(FindObjectsInactive.Include);
                if (!map) return;
            }
            // The game rebuilds its interface now and then.
            var now = Minimap(map);
            if (now == null) return;
            if (now != host || Playing.Now != game)
            {
                Restore();
                Build(now);
            }
            Zoom();
            if (!map.IsVisible) return;

            var state = GlobalStateManager.GameState;
            bool closes = Playing.Dodgeball && state.Phase == GamePhase.Play && state.IsOvertime;
            bool isBlue = PlayerRegistry.LocalPlayer && PlayerRegistry.LocalPlayer.Team == PlayerTeam.Blue;
            var next = CourtView.AreaNow;
            bool moved = Mathf.Abs(next.Side - area.Side) > 0.1f || Mathf.Abs(next.Back - area.Back) > 0.1f || next.IsCircle != area.IsCircle;
            // Competitive Adjustments can resize the arena, and what the map shows of it.
            var end = Playing.Volleyball ? VolleyMap.Corner : Arena.OnFloor(Court.HalfWidth, Court.HalfLength);
            if (moved || end != corner || map.Bounds != bounds || closes != closing || isBlue != blue)
            {
                area = next;
                corner = end;
                bounds = map.Bounds;
                closing = closes;
                blue = isBlue;
                foreach (var layer in new[] { floor, lines, gone, edge }) layer.MarkDirtyRepaint();
            }
            floor.style.opacity = SettingsManager.MinimapBackgroundOpacity;
            FollowWatched();
        }

        /// <summary>Before the frame is drawn, and before the game places anything in the next one: whoever has set the map back has done so by now.</summary>
        public static void LateTick()
        {
            if (host != null && map && Playing.Now == game) Zoom();
        }

        /// <summary>Gives the rink back.</summary>
        public static void Restore()
        {
            Unzoom();
            if (host == null) return;
            foreach (var layer in new[] { floor, lines, gone, edge }) layer.RemoveFromHierarchy();
            foreach (var part in replaced)
                if (part != null) part.style.display = StyleKeyword.Null;
            RepaintBalls();
            host = null;
        }

        private static void Zoom()
        {
            if (!Playing.Volleyball) return;
            // Competitive Adjustments sets it as well, when it resizes the arena.
            if (!zoomed || map.Bounds != zoom) rink = map.Bounds;
            zoom = VolleyMap.Around(rink);
            zoomed = true;
            if (map.Bounds != zoom) map.Bounds = zoom;
        }

        private static void Unzoom()
        {
            if (zoomed && map && map.Bounds == zoom) map.Bounds = rink;
            zoomed = false;
        }

        private static void Build(VisualElement minimap)
        {
            host = minimap;
            game = Playing.Now;
            replaced = new[] { Background(map), Foreground(map) };
            foreach (var part in replaced)
                if (part != null) part.style.display = DisplayStyle.None;
            floor = Layer(DrawFloor);
            lines = Layer(DrawLines);
            gone = Layer(DrawGone);
            edge = Layer(DrawEdge);
            // Under everything that moves.
            int at = 0;
            foreach (var layer in new[] { floor, lines, gone, edge }) host.Insert(at++, layer);

            ring = new VisualElement { pickingMode = PickingMode.Ignore };
            ring.style.position = Position.Absolute;
            ring.style.width = ring.style.height = RingSize;
            ring.style.borderTopLeftRadius = ring.style.borderTopRightRadius = ring.style.borderBottomLeftRadius = ring.style.borderBottomRightRadius = RingSize / 2f;
            ring.style.borderTopWidth = ring.style.borderBottomWidth = ring.style.borderLeftWidth = ring.style.borderRightWidth = 2f;
            ring.style.borderTopColor = ring.style.borderBottomColor = ring.style.borderLeftColor = ring.style.borderRightColor = Color.white;
            ring.style.display = DisplayStyle.None;
            edge.Add(ring);
            area = CourtView.AreaNow;
            RepaintBalls();
        }

        private static VisualElement Layer(System.Action<MeshGenerationContext> draw)
        {
            var layer = new VisualElement { name = "Dodgeball Court", pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.right = layer.style.top = layer.style.bottom = 0;
            layer.generateVisualContent = draw;
            return layer;
        }

        /// <summary>A ring around whoever you are watching.</summary>
        private static void FollowWatched()
        {
            var body = TeamCamera.Watching ? TeamCamera.Watching.PlayerBody : null;
            ring.style.display = body ? DisplayStyle.Flex : DisplayStyle.None;
            if (!body) return;
            var at = On(edge.contentRect, body.transform.position);
            ring.style.translate = new Translate(at.x - RingSize / 2f, at.y - RingSize / 2f);
        }

        // ---- drawing ----

        /// <summary>The way the game places players on it: your own half is at the bottom.</summary>
        public static Vector2 On(Rect rect, Vector3 at)
        {
            float turn = blue ? 1f : -1f;
            return rect.center + new Vector2(-(turn * at.x + bounds.center.x) / bounds.size.x * rect.width, (turn * at.z + bounds.center.z) / bounds.size.z * rect.height);
        }

        private static Vector2 On(Rect rect, Vector2 court) => On(rect, Arena.OnFloor(court.x, court.y));

        private static bool CanDraw(MeshGenerationContext context, out Rect rect)
        {
            rect = context.visualElement.contentRect;
            return map && bounds.size.x > 0f && bounds.size.z > 0f && rect.width > 0f && rect.height > 0f;
        }

        private static void DrawFloor(MeshGenerationContext context)
        {
            if (!CanDraw(context, out var rect)) return;
            var painter = context.painter2D;
            if (Playing.Volleyball)
            {
                VolleyMap.DrawFloor(painter, rect);
                return;
            }
            Trace(painter, rect, true, Box(-Court.HalfWidth, -Court.HalfLength, Court.HalfWidth, Court.HalfLength));
            painter.fillColor = Wood;
            painter.Fill();
        }

        public struct Line
        {
            public Color Color;
            public float Width;
            public bool Closed;
            public Vector2[] Points;
        }

        private static void DrawLines(MeshGenerationContext context)
        {
            if (!CanDraw(context, out var rect)) return;
            if (Playing.Volleyball)
            {
                Draw(context.painter2D, rect, VolleyMap.Lines());
                return;
            }
            var court = Wire.State.Court;
            // Where the closing court goes to next stands out.
            bool toDotted = closing && area.Back > court.DottedLine + 0.05f, toCircle = closing && !toDotted && !area.IsCircle;

            var all = new List<Line> { new Line { Color = White, Width = 2.5f, Closed = true, Points = Box(-Court.HalfWidth, -Court.HalfLength, Court.HalfWidth, Court.HalfLength) } };
            foreach (int side in new[] { 1, -1 })
            {
                var color = PlayerUtils.GetTeamColor(side > 0 ? PlayerTeam.Blue : PlayerTeam.Red);
                all.Add(new Line { Color = color, Width = 2.5f, Points = Across(side * court.BackLine, -Court.HalfWidth, Court.HalfWidth) });
                all.Add(new Line { Color = color, Width = 2f, Points = new[] { new Vector2(-GoalHalf, side * GoalZ), new Vector2(-GoalHalf, side * (GoalZ + GoalDepth)), new Vector2(GoalHalf, side * (GoalZ + GoalDepth)), new Vector2(GoalHalf, side * GoalZ) } });
                // The same dashes as on the floor.
                const int dashes = 11;
                float step = 2f * Court.HalfWidth / dashes;
                for (int i = 0; i < dashes; i++)
                {
                    float x = -Court.HalfWidth + (i + 0.5f) * step;
                    all.Add(new Line { Color = toDotted ? Closing : color, Width = 2f, Points = Across(side * court.DottedLine, x - step * 0.3f, x + step * 0.3f) });
                }
            }
            all.Add(new Line { Color = Violet, Width = 2.5f, Points = Across(0f, -Court.HalfWidth, Court.HalfWidth) });
            const int steps = 40;
            var circle = new Vector2[steps];
            for (int i = 0; i < steps; i++) circle[i] = Court.CircleRadius * new Vector2(Mathf.Cos(2f * Mathf.PI * i / steps), Mathf.Sin(2f * Mathf.PI * i / steps));
            all.Add(new Line { Color = toCircle ? Closing : Violet, Width = 2f, Closed = true, Points = circle });

            Draw(context.painter2D, rect, all);
        }

        private static void Draw(Painter2D painter, Rect rect, List<Line> all)
        {
            painter.lineJoin = LineJoin.Round;
            foreach (bool under in new[] { true, false })
                foreach (var line in all)
                {
                    Trace(painter, rect, line.Closed, line.Points);
                    painter.strokeColor = under ? Under : line.Color;
                    painter.lineWidth = under ? line.Width + 2f : line.Width;
                    painter.Stroke();
                }
        }

        /// <summary>Everything from the lines to the walls, which is out: always behind the back lines, and what sudden death has taken.</summary>
        private static void DrawGone(MeshGenerationContext context)
        {
            if (Playing.Volleyball || !CanDraw(context, out var rect)) return;
            var now = area.Outline();
            var walls = new Area { Side = Court.HalfWidth, Back = Court.HalfLength }.Outline();
            var mesh = context.Allocate((now.Count - 1) * 4, (now.Count - 1) * 6);
            for (int i = 0; i + 1 < now.Count; i++)
            {
                Color32 color = PlayerUtils.GetTeamColor(now[i].y + now[i + 1].y > 0f ? PlayerTeam.Blue : PlayerTeam.Red);
                color.a = closing ? (byte)110 : (byte)60;
                foreach (var corner in new[] { now[i], walls[i], walls[i + 1], now[i + 1] })
                {
                    var at = On(rect, corner);
                    mesh.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = color });
                }
            }
            // Clockwise on the screen, or it isn't drawn. The outline itself goes the other way, for both teams.
            for (int i = 0; i + 1 < now.Count; i++)
                foreach (int corner in new[] { 0, 2, 1, 0, 3, 2 }) mesh.SetNextIndex((ushort)(4 * i + corner));
        }

        private static void DrawEdge(MeshGenerationContext context)
        {
            if (!closing || !CanDraw(context, out var rect)) return;
            Trace(context.painter2D, rect, true, area.Outline().ToArray());
            context.painter2D.lineJoin = LineJoin.Round;
            context.painter2D.strokeColor = Closing;
            context.painter2D.lineWidth = 3f;
            context.painter2D.Stroke();
        }

        public static void Trace(Painter2D painter, Rect rect, bool close, params Vector2[] points)
        {
            painter.BeginPath();
            var last = On(rect, points[0]);
            painter.MoveTo(last);
            for (int i = 1; i < points.Length; i++)
            {
                var at = On(rect, points[i]);
                if ((at - last).sqrMagnitude < 0.01f) continue;    // a square corner of an area is many points in one place
                painter.LineTo(at);
                last = at;
            }
            if (close) painter.ClosePath();
        }

        public static Vector2[] Across(float z, float from, float to) => new[] { new Vector2(from, z), new Vector2(to, z) };
        public static Vector2[] Box(float x0, float z0, float x1, float z1) => new[] { new Vector2(x0, z0), new Vector2(x1, z0), new Vector2(x1, z1), new Vector2(x0, z1) };

        // ---- the balls ----

        private static void RepaintBalls() => host?.Query<VisualElement>(null, "minimapPuck").ForEach(ball => ball.MarkDirtyRepaint());

        /// <summary>The game draws a black puck.</summary>
        [HarmonyPatch(typeof(UIMinimap), "DrawPuckDot")]
        private static class BallDot
        {
            private static bool Prefix(MeshGenerationContext context)
            {
                if (!Playing.Either) return true;
                var rect = context.visualElement.contentRect;
                float radius = Mathf.Min(rect.width, rect.height) / 2f;
                if (!(radius > 0f)) return false;
                UIUtils.FillCircle(context.painter2D, rect.center, radius + 1f, Color.white);
                UIUtils.FillCircle(context.painter2D, rect.center, radius - 0.5f, Playing.BallColor);
                return false;
            }
        }
    }
}
