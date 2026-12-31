using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>For the test server: how a game of volleyball stands, and what real sticks do to the ball.</summary>
    internal static class VolleyChecks
    {
        private static int dumps;

        private static VolleyballGameMode Mode => GameModes.Selected is VolleyballGameMode mode && mode.IsInitialized ? mode : null;

        private static string Name(Player player) => player ? $"{player.Team}:{player.OwnerClientId}" : "nobody";

        public static void Dump()
        {
            var game = Managers.Game;
            string tag = " #" + ++dumps;    // the game drops log lines that repeat within a second
            var mode = Mode;
            Log.Info($"mode={GameModes.Current} phase={game.Phase} tick={game.Tick} ticking={game.IsTicking} rally={game.Period} score={game.BlueScore}-{game.RedScore} balls={PuckRegistry.GetPucks().Count}" + tag);
            if (mode == null) return;
            var court = mode.Field;
            Log.Info($"serving={mode.Serving} server={Name(mode.Server)} touches blue={mode.TouchesOf(PlayerTeam.Blue)} red={mode.TouchesOf(PlayerTeam.Red)} last={Name(mode.LastTouch)} all={mode.RallyTouches} ball of={mode.Course.By}{(mode.Course.Serve ? " (serve)" : "")} walls={mode.Course.Walls} "
                + $"court={court.HalfWidth * 2f:F1}x{court.HalfLength * 2f:F1} net={court.NetHeight:F2} fall={court.Fall:F2}" + tag);
            foreach (var p in PlayerRegistry.GetPlayers())
                Log.Info($"player {p.OwnerClientId} {p.Team} {p.Role} {p.Phase} g={p.Goals} a={p.Assists}" + (!p.PlayerBody ? " (no body)" :
                    $" at={Arena.ToCourt(p.PlayerBody.transform.position):F1} speed={p.PlayerBody.Rigidbody.linearVelocity.magnitude:F1} blade={(p.Stick ? Arena.ToCourt(p.Stick.BladeHandlePosition) : Vector3.zero):F1}") + tag);
            foreach (var puck in PuckRegistry.GetPucks())
                Log.Info($"ball {puck.NetworkObjectId}{(puck == mode.InPlay ? " in play" : "")} at={Arena.ToCourt(puck.transform.position):F2} speed={Arena.WayOnCourt(puck.Rigidbody.linearVelocity):F2}" + tag);
        }

        /// <summary>A made-up touch by this player.</summary>
        public static void Hit(Player player, Vector3 speed) => Mode?.Hit(player, Arena.WayInWorld(speed));

        /// <summary>The ball in play, or any other, is over there now and flies like that.</summary>
        public static void Put(Vector3 at, Vector3 speed)
        {
            var ball = Mode?.InPlay ? Mode.InPlay : PuckRegistry.GetPuck();
            if (!ball) return;
            ball.GetComponent<VolleyBall>().Lose();
            ball.Rigidbody.position = Arena.ToWorld(at);
            ball.Rigidbody.linearVelocity = Arena.WayInWorld(speed);
        }

        /// <summary>Everything a ball does for some seconds: what it touches and where it is ten times a second.</summary>
        public static IEnumerator Follow(Vector3 at, Vector3 speed, float seconds)
        {
            Puck ball = null;
            EventManager.Trigger(new PuckSpawnRequested(Arena.ToWorld(at), Quaternion.identity, false, puck => ball = puck));
            yield return new WaitForFixedUpdate();
            if (!ball) yield break;
            ball.Rigidbody.linearVelocity = Arena.WayInWorld(speed);
            var plan = new BallPath(at, speed);
            var court = Mode.Field;
            var touches = ball.gameObject.AddComponent<ShotChecks.Touches>();
            float start = Time.fixedTime, next = 0f, worst = 0f;
            while (Time.fixedTime - start < seconds)
            {
                yield return new WaitForFixedUpdate();
                if (!ball) yield break;
                plan.Go(court, Time.fixedDeltaTime);
                var now = Arena.ToCourt(ball.Rigidbody.position);
                float passed = Time.fixedTime - start;
                if (now.y > court.Lying + 0.05f) worst = Mathf.Max(worst, (now - plan.At).magnitude);
                if (touches.Any) Log.Info($"path {passed:F2} s touches {touches.Say()} at {now:F2} then {Arena.WayOnCourt(ball.Rigidbody.linearVelocity):F2}");
                touches.Forget();
                if (passed < next) continue;
                next += 0.1f;
                Log.Info($"path {passed:F2} s at {now:F2} planned {plan.At:F2}");
            }
            Log.Info($"path ends, planned up to {worst:F2} m elsewhere");
            EventManager.Trigger(new PuckDespawnRequested(ball));
        }

        /// <summary>From now on, or no longer: every step in which a stick has a ball.</summary>
        public static void Contacts(bool on) => VolleyBall.Watched = !on ? null : (which, player, raw, push, swing) =>
            Log.Info($"contact {which.Puck.NetworkObjectId} {Name(player)} {Time.fixedTime:F2} s at {raw.At:F2} came {Arena.WayOnCourt(which.Puck.VelocityBeforeCollisions):F1} raw {raw.Speed:F1} left {which.Path.Speed:F1} push {push:F2} swing {swing:F1} #{++dumps}");

        private static bool telling;

        /// <summary>From now on: how far everybody was from a ball that came down, and how long they had to get there.</summary>
        public static void Misses()
        {
            if (telling) return;
            telling = true;
            VolleyWire.Happened += happening =>
            {
                var mode = Mode;
                if (mode == null || happening.What == VolleyNews.Again || happening.What == VolleyNews.TooMany) return;
                var at = Arena.ToCourt(happening.Where);
                Log.Info($"missed at {at:F1} by " + string.Join(" ", PlayerRegistry.GetPlayers().Where(p => p.PlayerBody && p.Team != happening.Team)
                    .Select(p => Vector3.ProjectOnPlane(Arena.ToCourt(p.PlayerBody.transform.position) - at, Vector3.up).magnitude).OrderBy(far => far).Select(far => far.ToString("F1"))) + $" m #{++dumps}");
            };
        }

        /// <summary>Where the ball and every bot are and what they are up to, five times a second.</summary>
        public static IEnumerator Trace(float seconds)
        {
            var brain = HarmonyLib.AccessTools.Field(typeof(BotInputDriver), "brain");
            for (float until = Time.time + seconds; Time.time < until;)
            {
                yield return new WaitForSeconds(0.2f);
                var mode = Mode;
                if (mode == null || !mode.InPlay) continue;
                var ball = mode.InPlay.Rigidbody;
                Vector3 at = Arena.ToCourt(ball.position), way = Arena.WayOnCourt(ball.linearVelocity);
                Log.Info($"trace {Time.time:F1} rally {Managers.Game.Period} ball {at.x:F1},{at.y:F1},{at.z:F1} way {way.x:F1},{way.y:F1},{way.z:F1}{(mode.Server ? " served by " + Name(mode.Server) : "")} last {Name(mode.LastTouch)} | " + string.Join(" | ", PlayerRegistry.GetPlayers().Where(p => p.PlayerBody && p.TryGetComponent<BotInputDriver>(out _)).OrderBy(p => p.Team).Select(p =>
                {
                    Vector3 where = Arena.ToCourt(p.PlayerBody.transform.position), speed = p.PlayerBody.Rigidbody.linearVelocity, looks = p.PlayerBody.transform.forward;
                    return $"{Name(p)} {where.x:F1},{where.z:F1} doing {speed.x:F1},{speed.z:F1} looks {Mathf.Atan2(looks.x, looks.z) * Mathf.Rad2Deg:F0} {(brain.GetValue(p.GetComponent<BotInputDriver>()) as VolleyBot)?.Say()}";
                })));
            }
        }

        /// <summary>How far somebody gets from standing still in half a second, a whole one and so on. The way is given from where they look.</summary>
        public static IEnumerator Run(Player player, float angle, bool sprint)
        {
            var body = player.PlayerBody;
            if (!body || !player.TryGetComponent<BotInputDriver>(out var driver)) yield break;
            driver.SetBrain(new Runs(body.transform.position + body.transform.forward * 40f, false) { Stops = true });
            yield return new WaitForSeconds(2f);
            var start = body.transform.position;
            var way = Quaternion.Euler(0f, angle, 0f) * Vector3.ProjectOnPlane(body.transform.forward, Vector3.up).normalized;
            var said = new List<string>();
            var runs = new Runs(start + way * 40f, sprint);
            driver.SetBrain(runs);
            float since = Time.fixedTime;
            for (float next = 0.5f; next < 3.1f;)
            {
                yield return new WaitForFixedUpdate();
                if (Time.fixedTime - since < next) continue;
                said.Add($"{next:F1} s {Vector3.Dot(body.transform.position - start, way):F1} m at {Vector3.Dot(body.Rigidbody.linearVelocity, way):F1} m/s");
                next += 0.5f;
            }
            runs.Stops = true;
            Log.Info($"runs {angle:F0} degrees{(sprint ? " sprinting" : "")}: " + string.Join(", ", said));
        }

        private sealed class Runs : BotBrain
        {
            private readonly Vector3 to;
            private readonly bool sprint;
            public bool Stops;

            public Runs(Vector3 to, bool sprint) => (this.to, this.sprint) = (to, sprint);

            public override void Tick(in BotContext context, BotInputDriver driver)
            {
                if (Stops) driver.HoldFacing(to);
                else driver.MoveToward(to, sprint);
            }
        }

        /// <summary>
        /// Everybody serves with their real stick when it is their turn, each time differently: the ball lies to the left or
        /// right in front of them, and they swing at it so that it goes forward, more or less.
        /// </summary>
        /// <param name="how">1 from the floor, 2 popped up first and then hit out of the air.</param>
        public static IEnumerator Serves(float seconds, int seed, int how)
        {
            var random = new System.Random(seed);
            float Any(float from, float to) => from + (float)random.NextDouble() * (to - from);
            for (float until = Time.time + seconds; Time.time < until;)
            {
                yield return new WaitForFixedUpdate();
                var mode = Mode;
                if (mode == null || !mode.Server || !mode.InPlay || !mode.Server.PlayerBody) continue;
                var player = mode.Server;
                var body = player.PlayerBody;
                var input = player.PlayerInput;
                void Aim(float down, float yaw) => input.StickRaycastOriginAngleInput.ServerValue = VectorMath.Vector2Clamp(new Vector2(down, yaw), input.MinimumStickRaycastOriginAngle, input.MaximumStickRaycastOriginAngle);
                Aim(0f, 0f);
                // Beside the ball, looking at the net.
                int half = Court.Side(player.Team), hand = random.Next(2) * 2 - 1;
                var ball = Arena.ToCourt(mode.InPlay.transform.position);
                float aside = how == 3 ? Any(0f, 0.5f) : Any(0.9f, 1.5f), behind = how == 3 ? Any(-0.3f, 0.5f) : Any(0.2f, 0.9f);
                body.Rigidbody.position = Arena.ToWorld(new Vector3(ball.x + hand * aside, 0f, ball.z + half * behind));
                body.Rigidbody.linearVelocity = Vector3.zero;
                body.Rigidbody.rotation = Quaternion.LookRotation(Arena.WayInWorld(new Vector3(0f, 0f, -half)));
                yield return new WaitForSeconds(0.3f);
                if (!mode.Server || !mode.InPlay) continue;
                var there = body.transform.InverseTransformPoint(mode.InPlay.transform.position);
                float yaw = Mathf.Atan2(there.x, there.z) * Mathf.Rad2Deg, side = Mathf.Sign(there.x), origin = player.StickPositioner.RaycastOriginPosition.y - mode.InPlay.transform.position.y;
                float pitch = Mathf.Atan2(origin, new Vector2(there.x, there.z).magnitude) * Mathf.Rad2Deg, back = Any(40f, 80f), swing = Any(0.1f, 0.4f);
                bool early;
                if (how == 2)
                {
                    // Slowly from the side, which pops it up.
                    foreach (float up in new[] { 45f, 30f, 15f, 0f })
                    {
                        Aim(pitch - up, yaw + side * 40f);
                        yield return new WaitForSeconds(up > 40f ? 0.4f : 0.12f);
                    }
                    for (float start = Time.time, slow = Any(0.6f, 1.2f); mode.Server && Time.time - start < 1.6f;)
                    {
                        Aim(pitch, yaw + side * Mathf.Lerp(40f, -10f, (Time.time - start) / slow));
                        yield return new WaitForFixedUpdate();
                    }
                    if (mode.Server || !mode.InPlay) { Log.Info($"served {++dumps}: missed it"); continue; }
                    // Then the stick goes back and up, until the ball comes down to it.
                    float hitsAt = Any(2.25f, 2.7f), top = 0f;
                    early = false;
                    bool gone = false;
                    while (true)
                    {
                        if (!mode.InPlay || mode.RallyTouches == 0) { gone = true; break; }
                        var up = new BallPath(Arena.ToCourt(mode.InPlay.Rigidbody.position), Arena.WayOnCourt(mode.InPlay.Rigidbody.linearVelocity));
                        top = Mathf.Max(top, up.At.y);
                        if (!up.ComesDown(mode.Field, hitsAt, out var meets, out float left)) { gone = true; break; }
                        // They walk to beside where it comes down, and turn to it: a stick goes from side to side.
                        body.Rigidbody.position = Vector3.MoveTowards(body.Rigidbody.position, Arena.ToWorld(new Vector3(meets.x + hand * aside, 0f, meets.z + half * 0.3f)), 4f * Time.fixedDeltaTime);
                        body.Rigidbody.rotation = Quaternion.RotateTowards(body.Rigidbody.rotation, Quaternion.LookRotation(Arena.WayInWorld(new Vector3(-hand, 0f, -half * 0.3f))), 240f * Time.fixedDeltaTime);
                        there = body.transform.InverseTransformPoint(Arena.ToWorld(meets));
                        yaw = Mathf.Atan2(there.x, there.z) * Mathf.Rad2Deg;
                        side = Mathf.Sign(body.transform.InverseTransformDirection(Arena.WayInWorld(new Vector3(0f, 0f, half))).x);
                        pitch = Mathf.Atan2(player.StickPositioner.RaycastOriginPosition.y - Arena.ToWorld(meets).y, new Vector2(there.x, there.z).magnitude) * Mathf.Rad2Deg;
                        if (up.Speed.y < 0f && up.At.y < hitsAt || left < swing / 2f) break;
                        Aim(pitch, yaw + side * back);
                        yield return new WaitForFixedUpdate();
                    }
                    if (gone) { Log.Info($"served {++dumps}: lost it"); continue; }
                    Log.Info($"tossed {++dumps}: up to {top:F1} m, {there.magnitude:F1} m away");
                }
                else
                {
                    Aim(pitch - 35f, yaw + side * back);
                    yield return new WaitForSeconds(0.3f);
                    early = !mode.Server;
                }
                for (float start = Time.time; Time.time - start < swing + 0.2f;)
                {
                    float part = Mathf.Clamp01((Time.time - start) / swing);
                    Aim(how == 2 ? pitch + Mathf.Lerp(12f, -12f, part) : pitch - 35f * Mathf.Max(0f, 1f - 3f * part), yaw + side * Mathf.Lerp(back, -back, part));
                    yield return new WaitForFixedUpdate();
                }
                if (mode.Server || !mode.InPlay || how == 2 && mode.HitsToServe < 2)
                {
                    Log.Info($"served {++dumps}: missed it");
                    yield return new WaitUntil(() => Mode == null || Mode.Server || !Mode.InPlay);
                    continue;
                }
                var path = new BallPath(Arena.ToCourt(mode.InPlay.Rigidbody.position), Arena.WayOnCourt(mode.InPlay.Rigidbody.linearVelocity));
                var course = mode.Course;
                path.Ends(mode.Field, mode.Field.Lying, course, out var where, out float after, out bool isOut);
                Log.Info($"served {++dumps}: by {Name(player)}{(early ? " too early" : "")} swing {swing:F2} s, then {path.Speed:F1}, {(isOut ? "OUT" : where.z * half < 0f ? "over" : "SHORT")} at {where:F1} in {after:F1} s");
                Aim(45f, 0f);
                yield return new WaitUntil(() => Mode == null || Mode.Server || !Mode.InPlay);
            }
            Log.Info($"served {++dumps}: that is all");
        }

        /// <summary>
        /// The player, who stands still, plays balls that come down in front of them with their real stick, each time
        /// differently. One line for each: whether the stick got it, and where it went from there.
        /// </summary>
        /// <param name="how">0 anything, 1 the blade waits on the floor where the ball comes down, 2 held out under it, 3 swung at it, 4 swung forward and down at it overhead.</param>
        public static IEnumerator Balls(Player player, float seconds, int seed, int how)
        {
            var random = new System.Random(seed);
            float Any(float from, float to) => from + (float)random.NextDouble() * (to - from);
            var input = player.PlayerInput;
            void Aim(float down, float yaw) => input.StickRaycastOriginAngleInput.ServerValue = VectorMath.Vector2Clamp(new Vector2(down, yaw), input.MinimumStickRaycastOriginAngle, input.MaximumStickRaycastOriginAngle);
            int got = 0, up = 0, over = 0, all = 0;
            var speeds = new List<float>();
            for (float until = Time.time + seconds; Time.time < until;)
            {
                var mode = Mode;
                if (mode == null || !player || !player.PlayerBody) yield break;
                var court = mode.Field;
                var body = player.PlayerBody.transform;
                int half = Court.Side(player.Team), way = how > 0 ? how : random.Next(1, 4);
                // Where it would come down on the floor, seen from the player, and at what the stick aims.
                var there = Quaternion.Euler(0f, way == 4 ? (random.Next(2) * 2 - 1) * Any(30f, 80f) : Any(-60f, 60f), 0f) * Vector3.forward * Any(1.2f, 2.2f);
                var spot = body.TransformPoint(there);
                float yaw = Vector3.SignedAngle(Vector3.forward, there, Vector3.up), above = way == 1 ? 0f : way == 4 ? Any(2.2f, 2.9f) : Any(0.4f, 1.5f), off = Any(-8f, 8f);
                var origin = player.StickPositioner.RaycastOriginPosition;
                float pitch = Mathf.Atan2(origin.y - above - 0.03f, new Vector2(spot.x - origin.x, spot.z - origin.z).magnitude) * Mathf.Rad2Deg;
                float sweep = way >= 3 ? (random.Next(2) * 2 - 1) * Any(30f, 80f) : 0f, lift = way >= 3 && random.Next(2) == 0 ? Any(10f, 30f) : 0f, swing = Any(0.12f, 0.35f);
                Aim(pitch + lift, yaw + off - sweep);
                if (way == 4) (sweep, lift) = (-Mathf.Sign(yaw) * Mathf.Abs(sweep), -Any(10f, 30f));
                if (way == 4) Aim(pitch + lift, yaw + off - sweep);
                yield return new WaitForSeconds(0.4f);

                Puck ball = null;
                float high = Any(2.5f, 5f), fall = Mathf.Sqrt(2f * (high - above) / court.Fall);
                var drift = new Vector3(Any(-3f, 3f), 0f, Any(-3f, 3f));
                EventManager.Trigger(new PuckSpawnRequested(new Vector3(spot.x, Arena.ToWorld(Vector3.up * high).y, spot.z) - drift * fall, Quaternion.identity, false, puck => ball = puck));
                yield return new WaitForFixedUpdate();
                if (!ball) continue;
                ball.Rigidbody.linearVelocity = drift;
                var touches = ball.gameObject.AddComponent<ShotChecks.Touches>();
                float start = Time.fixedTime, touchedAt = -1f, top = 0f;
                Vector3 sent = Vector3.zero, from = Vector3.zero;
                bool down = false, crossed = false, before = false;
                string rules = null;
                while (ball && !down && Time.fixedTime - start < 7f)
                {
                    yield return new WaitForFixedUpdate();
                    if (!ball || !player || !player.PlayerBody) break;
                    float passed = Time.fixedTime - start;
                    if (way >= 3)
                    {
                        float part = Mathf.Clamp01((passed - (fall - swing / 2f)) / swing);
                        Aim(Mathf.Lerp(pitch + lift, pitch - lift, part), yaw + off + Mathf.Lerp(-sweep, sweep, part));
                    }
                    var at = Arena.ToCourt(ball.Rigidbody.position);
                    if (touches.Stick)
                    {
                        if (touchedAt < 0f) from = at;
                        touchedAt = passed;
                        sent = Arena.WayOnCourt(ball.Rigidbody.linearVelocity);
                    }
                    else if (touches.Floor) (down, before) = (true, touchedAt < 0f);
                    touches.Forget();
                    if (rules == null && touchedAt >= 0f && passed - touchedAt > 0.03f)
                    {
                        bool isOut = new BallPath(at, Arena.WayOnCourt(ball.Rigidbody.linearVelocity)).Ends(court, court.Lying, new Course { By = player.Team, }, out var ends, out _, out isOut) && isOut;
                        rules = isOut ? $"OUT at {ends:F1}" : "in";
                    }
                    if (touchedAt >= 0f) top = Mathf.Max(top, at.y);
                    if (at.z * half < 0f) crossed = true;
                }
                if (!ball) continue;
                all++;
                var end = Arena.ToCourt(ball.Rigidbody.position);
                if (!before && touchedAt >= 0f)
                {
                    got++;
                    if (top > court.OverNet) up++;
                    if (crossed) over++;
                    speeds.Add(new Vector2(sent.x, sent.z).magnitude);
                }
                Log.Info($"played {all}: {(way == 1 ? "waits" : way == 2 ? "holds" : way == 3 ? "swings" : "smashes")} {(before || touchedAt < 0f ? "MISSED" : $"at {from:F1} sent {sent:F1} up to {top:F1} m, {(crossed ? "over the net" : "same side")}, down at {end:F1} after {Time.fixedTime - start - touchedAt:F1} s, {rules}")}");
                EventManager.Trigger(new PuckDespawnRequested(ball));
            }
            speeds.Sort();
            Log.Info($"played {all} balls: {got} got, {up} of them higher than the net, {over} over it, along the floor {(speeds.Count > 0 ? $"{speeds[speeds.Count / 2]:F1} m/s, the fastest {speeds[speeds.Count - 1]:F1}" : "-")}");
            Aim(45f, 0f);
        }
    }
}
