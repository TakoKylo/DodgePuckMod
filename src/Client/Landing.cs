using UnityEngine;
using UnityEngine.Rendering;

namespace Dodgeball
{
    /// <summary>
    /// Where a volleyball will come down: a spot on the floor, and a ring around it that closes until the ball is there.
    /// From below it is hard to see where a high ball is going. The ball that waits for a serve has a ring as well. What
    /// is yours, on your side or to serve, is yellow, the rest is white. A ball that is going to be out has a red one with a
    /// cross, which goes along under it: where it is out is mostly behind whoever has to leave it. A server can turn this off.
    /// </summary>
    internal sealed class Landing
    {
        private const float Above = 0.012f;         // the floor
        private const float FromSeconds = 0.3f;     // a ball that is nearly down needs none
        private const float FromHeight = 1f;        // nor does one that only hops
        private const float WidePerSecond = 0.85f, Widest = 1.5f;
        private const float FadeSeconds = 0.12f, GlideSeconds = 0.07f, JumpsFrom = 0.8f;
        private const float IntoNet = 1f;

        private static readonly int Tint = Shader.PropertyToID("_Color");
        private static readonly Color Yours = new Color(1f, 0.80f, 0.16f), Theirs = new Color(1f, 1f, 1f, 0.6f), Out = new Color(1f, 0.22f, 0.16f);

        // The news of a wall is here a moment before the ball is at it on the screen, and until then that wall would count twice.
        private const float SureSeconds = 0.12f;

        private const float Cross = 0.5f, Bar = 0.09f;      // from its middle, in metres

        private static Mesh ringMesh, spotMesh, crossMesh;

        private readonly Puck puck;
        private readonly Renderer ring, spot, cross;
        private readonly GameObject both;
        private readonly MaterialPropertyBlock look = new MaterialPropertyBlock();
        private Vector3 before;         // where the ball was last, on its side of the net
        private Vector3 shownAt;
        private float shown;            // 0 to 1
        private float closes;           // how far the ring still is from the spot
        private float outFor;           // for how long it has been going to be out

        public Landing(Puck puck)
        {
            this.puck = puck;
            if (!ringMesh) ringMesh = Flat(model => model.PaintRing(Color.white, 0f, 0.94f, 1f, 64), "Volleyball Ring");
            if (!spotMesh) spotMesh = Flat(model => { model.PaintRing(new Color(1f, 1f, 1f, 0.28f), 0f, 0f, 0.86f, 40); model.PaintRing(Color.white, 0f, 0.86f, 1f, 40); }, "Volleyball Spot");
            if (!crossMesh) crossMesh = Flat(model => { model.Paint(Color.white, 0f, -Cross, -Bar, Cross, Bar); model.Paint(Color.white, 0f, -Bar, -Cross, Bar, Cross); }, "Volleyball Cross");
            both = new GameObject("Volleyball Landing");
            ring = Look.Place(both.transform, "Ring", ringMesh, Look.Clear);
            spot = Look.Place(both.transform, "Spot", spotMesh, Look.Clear);
            cross = Look.Place(both.transform, "Cross", crossMesh, Look.Clear);
            cross.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            both.SetActive(false);
        }

        private static Mesh Flat(System.Action<Solid> paint, string name)
        {
            var model = new Solid();
            paint(model);
            return model.ToMesh(name);
        }

        public void Remove()
        {
            if (both) Object.Destroy(both);
        }

        public static void Clean()
        {
            if (ringMesh) Object.Destroy(ringMesh);
            if (spotMesh) Object.Destroy(spotMesh);
            if (crossMesh) Object.Destroy(crossMesh);
            ringMesh = spotMesh = crossMesh = null;
        }

        public void Tick()
        {
            var state = VolleyWire.State;
            var court = state.Court;
            var at = Arena.ToCourt(puck.transform.position);
            bool isMine = false, on = false, isOut = false;
            if (state.Active && court.ShowsLanding)
            {
                var me = PlayerRegistry.LocalPlayer;
                if (GlobalStateManager.GameState.Phase == GamePhase.Play && state.Serves != PlayerTeam.None)
                {
                    on = true;
                    isMine = me && me.NetworkObjectId == state.Server;
                    closes = 0.35f + 0.06f * Mathf.Sin(Time.unscaledTime * 5f);
                }
                else
                {
                    var speed = Arena.WayOnCourt(BallView.SpeedOf(puck, out var from));
                    var ball = at;
                    at = OnItsSide(Arena.ToCourt(from), court);
                    float top = at.y + (speed.y > 0f ? speed.y * speed.y / (2f * court.Fall) : 0f);
                    if (top > court.Lying + FromHeight && Ends(new BallPath(at, speed), state, out var where, out float seconds, out isOut) && seconds > (shown > 0f ? 0f : FromSeconds))
                    {
                        on = true;
                        isMine = me && PlayerUtils.IsPlayingTeam(me.Team) && where.z * Court.Side(me.Team) > 0f;
                        closes = Mathf.Min(Widest, seconds * WidePerSecond);
                        at = isOut ? ball : where;
                    }
                }
            }

            float had = shown;
            shown = Mathf.MoveTowards(shown, on ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
            if (shown <= 0f)
            {
                if (had > 0f) both.SetActive(false);
                return;
            }
            if (had <= 0f) both.SetActive(true);
            if (on)
            {
                // It is worked out anew all the time, and that shouldn't show. Off a stick it is somewhere else at once.
                bool jumps = had <= 0f || (at - shownAt).sqrMagnitude > JumpsFrom * JumpsFrom;
                shownAt = jumps ? at : Vector3.Lerp(at, shownAt, Mathf.Exp(-Time.unscaledDeltaTime / GlideSeconds));
            }
            both.transform.position = Arena.OnFloor(shownAt.x, shownAt.z) + Vector3.up * Above;
            float size = court.BallRadius;
            spot.transform.localScale = Vector3.one * size;
            ring.transform.localScale = Vector3.one * (size + closes);
            // Red alone can't be seen on red's floor.
            spot.enabled = !isOut;
            cross.enabled = isOut;
            if (isOut)
            {
                look.SetColor(Tint, new Color(1f, 1f, 1f, shown));
                cross.SetPropertyBlock(look);
            }
            var color = isOut ? Out : isMine ? Yours : Theirs;
            color.a *= shown;
            look.SetColor(Tint, color);
            spot.SetPropertyBlock(look);
            // Further out it is thinner on the eye, as it has further to go.
            color.a *= Mathf.Lerp(1f, 0.55f, closes / Widest);
            look.SetColor(Tint, color);
            ring.SetPropertyBlock(look);
        }

        /// <summary>Where it comes down, or where it is out.</summary>
        private bool Ends(BallPath path, VolleyState state, out Vector3 where, out float seconds, out bool isOut)
        {
            bool ends = path.Ends(state.Court, state.Court.Lying, state.Course, out where, out seconds, out isOut);
            outFor = isOut ? outFor + Time.unscaledDeltaTime : 0f;
            if (!isOut || state.Course.Walls == 0 || outFor > SureSeconds) return ends;
            isOut = false;
            return path.ComesDown(state.Court, state.Court.Lying, out where, out seconds);
        }

        /// <summary>On the screen a fast ball gets some way into the net before it comes back off it. It isn't on the other side then.</summary>
        private Vector3 OnItsSide(Vector3 at, in VolleyCourt court)
        {
            bool inNet = before.z * at.z < 0f && Mathf.Abs(at.z) < IntoNet && Mathf.Lerp(before.y, at.y, before.z / (before.z - at.z)) < court.NetHeight;
            if (!inNet) return before = at;
            at.z = Mathf.Sign(before.z) * court.BallRadius;
            return at;
        }
    }
}
