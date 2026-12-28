using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// For the test kit: does only a ball in the air put people out? <see cref="Watch"/> follows every ball
    /// by where it is and how its speed changes, not by the collisions <see cref="Flight"/> goes by, and
    /// says of each hit whether the two agree. <see cref="Storm"/> gives it a lot of shots to look at, and
    /// <see cref="Swing"/> makes a shot with a real stick.
    /// </summary>
    internal static class ShotChecks
    {
        private const float FloorY = 0.028f, Leeway = 0.055f;

        private sealed class Track
        {
            public Vector3 At, Speed;
            public float CourtAt = -1f, CourtBefore = -1f;     // the last time, and the last one that was not just now
            public readonly Queue<float> JustNow = new Queue<float>();
            public string Court = "";
            public Contacts Contacts;
            public readonly Dictionary<Player, float> Sticks = new Dictionary<Player, float>();
            public Player Holder;
            public float HeldSince, CaughtAt = -1f;
            public readonly HashSet<Player> FromUp = new HashSet<Player>();
            public readonly List<string> Said = new List<string>();     // what Unity reported lately

            public void StickOn(Player player, float height)
            {
                float now = Time.fixedTime;
                if (GameModes.Selected is DodgeballGameMode mode && mode.IsOut(player)) return;
                if (player != Holder || now - Sticks[player] > 0.1f) HeldSince = now;
                Holder = player;
                if (height > 0.15f) FromUp.Add(player); else FromUp.Remove(player);
                Sticks[player] = now;
                if (now - HeldSince >= 0.19f) CaughtAt = now;
            }
        }

        /// <summary>On a ball: everything Unity says it touches in a step.</summary>
        private sealed class Contacts : MonoBehaviour
        {
            private readonly SortedSet<string> names = new SortedSet<string>();

            public string Take()
            {
                string all = string.Join(" ", names);
                names.Clear();
                return all;
            }

            private void OnCollisionEnter(Collision collision) => names.Add("+" + Name(collision));
            private void OnCollisionStay(Collision collision) => names.Add(Name(collision));
            private static string Name(Collision collision) =>
                $"{collision.gameObject.name}/{collision.collider.name}[{LayerMask.LayerToName(collision.collider.gameObject.layer)}]({(collision.contactCount > 0 ? collision.GetContact(0).separation : 9f):F3},{collision.impulse.magnitude:F2}"
                + (Flight.Reaches(collision, out float when) ? $",{when * 1000f:F1}ms)" : ")");
        }

        private static readonly Dictionary<Puck, Track> tracks = new Dictionary<Puck, Track>();
        private static readonly List<GameEvent> hits = new List<GameEvent>();
        private static readonly Dictionary<ulong, float> revived = new Dictionary<ulong, float>(), outAt = new Dictionary<ulong, float>();
        private static readonly EventListener listener = new EventListener();
        private static bool watching;
        private static int good, wrong, harmless, missed, ties;

        private static float Radius => Wire.State.Court.BallRadius;

        public static void Watch()
        {
            good = wrong = harmless = missed = ties = 0;
            if (watching) return;
            watching = true;
            listener.Subscribe<PuckTouched>(touch => { if (touch.IsStick && touch.Puck) TrackOf(touch.Puck).StickOn(touch.Player, Height(touch.Puck)); });
            Wire.Happened += happening =>
            {
                if (happening.What == Happening.Revived) revived[happening.Subject] = Time.fixedTime;
                if (happening.What == Happening.Hit) outAt[happening.Subject] = Time.fixedTime;
                if (happening.What == Happening.Hit || happening.What == Happening.HarmlessHit) hits.Add(happening);
            };
            PhysicsManager.OnAfterSimulate += Look;
        }

        public static void Sum() => Log.Info($"shots: {good} hits in the air, {wrong} hits after a bounce, {harmless} harmless after a bounce, {missed} harmless but in the air, {ties} that bounced as they hit, within 0.01 s");

        private static float Height(Puck ball) => ball.Rigidbody.position.y - Radius - FloorY;

        private static Track TrackOf(Puck ball)
        {
            if (!tracks.TryGetValue(ball, out var track))
                tracks[ball] = track = new Track { At = ball.transform.position, Speed = ball.Rigidbody.linearVelocity, Contacts = ball.gameObject.AddComponent<Contacts>() };
            return track;
        }

        private static void Forget(Puck ball)
        {
            if (tracks.TryGetValue(ball, out var track) && track.Contacts) Object.Destroy(track.Contacts);
            tracks.Remove(ball);
        }

        private static void Look(float step)
        {
            var balls = PuckRegistry.GetPucks().Where(p => p && !p.IsReplay).ToList();
            foreach (var gone in tracks.Keys.Where(p => !p || !balls.Contains(p)).ToList()) tracks.Remove(gone);
            foreach (var ball in balls)
            {
                var track = TrackOf(ball);
                Vector3 at = ball.Rigidbody.position, speed = ball.Rigidbody.linearVelocity;
                string met = Met(ball, track, at, speed, step, balls);
                // Within a step or two there is no telling from outside what came first.
                while (track.JustNow.Count > 0 && track.JustNow.Peek() < Time.fixedTime - 1.5f * step) track.CourtBefore = track.JustNow.Dequeue();
                string said = track.Contacts.Take();
                if (said != "" || met != null) track.Said.Add($"\n        {Time.fixedTime:F2} y={Height(ball):F3} v={track.Speed.ToString("F1")}->{speed.ToString("F1")} {(met != null ? "MET " + met + " " : "")}{said}");
                if (track.Said.Count > 12) track.Said.RemoveAt(0);
                if (met != null)
                {
                    track.CourtAt = Time.fixedTime;
                    track.JustNow.Enqueue(Time.fixedTime);
                    track.Court = met;
                }
                foreach (var player in PlayerRegistry.GetPlayers())
                    if (player && player.Stick && ball.CollisionReporter.IsTouching(player.Stick.gameObject)) track.StickOn(player, Height(ball));
            }
            foreach (var ball in balls)
            {
                tracks[ball].At = ball.Rigidbody.position;
                tracks[ball].Speed = ball.Rigidbody.linearVelocity;
            }
            foreach (var hit in hits) Judge(hit, balls);
            hits.Clear();
        }

        /// <summary>What it came off or lies against, going by how it moves.</summary>
        private static string Met(Puck ball, Track before, Vector3 at, Vector3 speed, float step, List<Puck> balls)
        {
            // Right at a surface, or turned round where it can have been there within this step.
            bool Off(float was, float gap, float into, float outOf) =>
                gap < 0.003f || (into > 0.3f && outOf > 0f && (gap < outOf * step + 0.01f || was < into * step + 0.01f));
            if (Off(before.At.y - Radius - FloorY, at.y - Radius - FloorY, -before.Speed.y, speed.y)) return "floor";
            float side = Mathf.Sign(at.x), end = Mathf.Sign(at.z), x = Court.HalfWidth - Radius, z = Court.HalfLength - Radius;
            if (Off(x - before.At.x * side, x - at.x * side, before.Speed.x * side, -speed.x * side)) return "side wall";
            if (Off(z - before.At.z * end, z - at.z * end, before.Speed.z * end, -speed.z * end)) return "end wall";
            Vector3 Jolt(Vector3 was, Vector3 becomes)
            {
                var jolt = becomes - was - Physics.gravity * step;
                return jolt.magnitude > 0.3f + 0.01f * becomes.magnitude ? jolt : Vector3.zero;
            }
            var jolt = Jolt(before.Speed, speed);
            bool jolted = jolt != Vector3.zero;
            if (jolted && Mathf.Abs(at.x) < 2.2f && Mathf.Abs(Mathf.Abs(at.z) - 40.5f) < 2f) return "goal";
            foreach (var other in balls)
            {
                if (other == ball) continue;
                float apart = Vector3.Distance(at, other.Rigidbody.position) - 2f * Radius;
                var otherSpeed = other.Rigidbody.linearVelocity;
                float closing = (speed - otherSpeed).magnitude;
                // They push each other opposite ways. Two that come off the same stick or body go the same way,
                // and one that only flies past another goes on as it was. So do two that brush past each other,
                // but then they overlap.
                if (apart < -0.003f || (apart < 0.003f && closing < 1f) || (Vector3.Dot(jolt, Jolt(TrackOf(other).Speed, otherSpeed)) < 0f && apart < closing * step + 0.01f)) return "ball";
            }
            return null;
        }

        private static void Judge(GameEvent hit, List<Puck> balls)
        {
            var ball = balls.OrderBy(b => Vector3.Distance(b.Rigidbody.position, hit.Where)).FirstOrDefault();
            var target = Find(hit.Subject);
            if (!ball || !target || Managers.Game.Phase != GamePhase.Play && hit.What == Happening.HarmlessHit) return;
            var track = tracks[ball];
            float now = Time.fixedTime;
            bool Clean(KeyValuePair<Player, float> stick) => track.CourtBefore <= stick.Value + (track.FromUp.Contains(stick.Key) ? 0f : Leeway);
            bool tie = track.JustNow.Count > 0;
            string story = $"{Name(target)} at {hit.Where.ToString("F2")}, {track.Court} {now - track.CourtAt:F3} s ago, sticks "
                + string.Join(" ", track.Sticks.Where(s => s.Key && now - s.Value < 5f).Select(s => $"{Name(s.Key)} {now - s.Value:F3}"
                    + (outAt.TryGetValue(s.Key.NetworkObjectId, out float wentOut) ? $" (out {wentOut - s.Value:F3} after)" : "")));
            if (hit.What == Happening.Hit)
            {
                var shooter = Find(hit.Other);
                if (shooter && track.Sticks.TryGetValue(shooter, out float had) && Clean(new KeyValuePair<Player, float>(shooter, had)))
                {
                    if (tie) ties++;
                    else good++;
                }
                else
                {
                    wrong++;
                    Log.Info($"WRONG: {Name(shooter)} put out {story}{string.Concat(track.Said)}");
                }
                return;
            }
            bool protectedStill = revived.TryGetValue(hit.Subject, out float back) && now - back < 3f;
            // Somebody hit in the very step they shoot hasn't shot any more.
            bool WentOut(KeyValuePair<Player, float> stick) => outAt.TryGetValue(stick.Key.NetworkObjectId, out float at) && Mathf.Abs(at - stick.Value) < 0.015f;
            bool Shot(KeyValuePair<Player, float> stick) => stick.Key && stick.Key.Team != target.Team && Clean(stick) && !WentOut(stick) && (stick.Key == track.Holder || track.CaughtAt < stick.Value);
            if (!protectedStill && track.Sticks.Any(Shot))
            {
                if (tie)
                {
                    ties++;
                    Log.Info("harmless, too close to call: " + story);
                    return;
                }
                missed++;
                Log.Info("MISSED: no hit on " + story + string.Concat(track.Said));
                return;
            }
            harmless++;
            Log.Info("harmless: " + story);
        }

        private static Player Find(ulong id) => PlayerRegistry.GetPlayers().FirstOrDefault(p => p && p.NetworkObjectId == id);
        private static string Name(Player player) => player ? player.Team + " " + player.OwnerClientId : "nobody";

        /// <summary>Shots of every kind at whoever stands, by whoever stands, for some seconds.</summary>
        public static IEnumerator Storm(float seconds, int perSecond, int seed)
        {
            var random = new System.Random(seed);
            float Any(float from, float to) => from + (float)random.NextDouble() * (to - from);
            T One<T>(IList<T> from) => from[random.Next(from.Count)];
            // Enough balls for each to fly for a second or so.
            for (int i = PuckRegistry.GetPucks().Count; i < perSecond; i++)
                EventManager.Trigger(new PuckSpawnRequested(new Vector3(Any(-20f, 20f), 1f, Any(-25f, 25f)), Quaternion.identity, false, null));
            for (float until = Time.time + seconds, next = 0f; Time.time < until;)
            {
                yield return new WaitForFixedUpdate();
                if (Time.time < next || !(GameModes.Selected is DodgeballGameMode mode) || !mode.IsInitialized || Managers.Game.Phase != GamePhase.Play) continue;
                next = Time.time + 1f / perSecond;
                var standing = PlayerRegistry.GetPlayers().Where(p => p && p.PlayerBody && p.Phase == PlayerPhase.Play && !mode.IsOut(p)).ToList();
                // Not one that is still somebody's shot, even if it only just left their stick: it would go on being theirs as well.
                var ball = PuckRegistry.GetPucks().Where(p => p && !p.IsReplay && !p.HasStickContact && !(p.TryGetComponent<Flight>(out var flight) && flight.IsSomebodys))
                    .OrderBy(p => p.Rigidbody.linearVelocity.sqrMagnitude).FirstOrDefault();
                if (standing.Count == 0 || !ball) continue;
                var target = One(standing);
                var shooters = standing.Where(p => p.Team != target.Team).ToList();
                if (shooters.Count == 0) continue;
                var shooter = One(shooters);

                Vector3 body = target.PlayerBody.transform.position, side = Vector3.back * Court.Side(target.Team);     // towards the shooter
                var from = body + side * Any(2f, 14f) + Vector3.right * Any(-5f, 5f);
                from.x = Mathf.Clamp(from.x, -21f, 21f);
                from.y = random.Next(2) == 0 ? Radius + FloorY : Any(0.4f, 1.8f);
                if (PuckRegistry.GetPucks().Any(p => p && p != ball && Vector3.Distance(p.Rigidbody.position, from) < 3f * Radius)) continue;
                var aim = body + Vector3.right * Any(-0.3f, 0.3f) + Vector3.up * Any(0.3f, 1.7f);
                float pace = Any(9f, 27f);
                Vector3 way;
                switch (random.Next(6))
                {
                    case 0:     // on the bounce
                        var floor = Vector3.Lerp(body, from, Any(0.1f, 0.8f));
                        floor.y = Radius + FloorY;
                        from.y = Any(0.8f, 2f);
                        way = (floor - from).normalized * pace;
                        break;
                    case 1:     // off the side wall
                        float wall = Mathf.Sign(body.x + 0.01f) * (Court.HalfWidth - Radius);
                        way = Arc(ball, new Vector3(2f * wall - aim.x, aim.y, aim.z) - from, pace);
                        break;
                    case 2:     // along the floor
                        from.y = Radius + FloorY;
                        way = Vector3.ProjectOnPlane(aim - from, Vector3.up).normalized * pace;
                        break;
                    case 3:     // at their feet
                        way = Arc(ball, body + side * 0.35f + Vector3.up * Any(0.2f, 0.45f) - from, pace);
                        break;
                    default:
                        way = Arc(ball, aim - from, pace);
                        break;
                }
                ball.Rigidbody.position = ball.transform.position = from;
                ball.Rigidbody.angularVelocity = Vector3.zero;
                Forget(ball);
                Flight.Throw(ball, shooter, Vector3.ClampMagnitude(way, 30f));
            }
            Log.Info("storm over");
        }

        private static Vector3 Arc(Puck ball, Vector3 way, float pace) => TestBotBrain.Arc(ball, way, way.magnitude / pace);

        /// <summary>The player swings a real stick at a ball in front of them. Says what the ball touches from then on.</summary>
        public static IEnumerator Swing(Player player, float pitch, float from, float to, float seconds, int blade, Vector3 place, float lift)
        {
            var input = player.PlayerInput;
            var body = player.PlayerBody.transform;
            void Aim(float down, float yaw) => input.StickRaycastOriginAngleInput.ServerValue = VectorMath.Vector2Clamp(new Vector2(down, yaw), input.MinimumStickRaycastOriginAngle, input.MaximumStickRaycastOriginAngle);
            input.BladeAngleInput.ServerValue = (sbyte)blade;
            Aim(pitch - 25f, from);
            yield return new WaitForSeconds(0.5f);
            Puck ball = null;
            var at = body.TransformPoint(place);
            at.y = Mathf.Max(place.y, Radius + FloorY);
            EventManager.Trigger(new PuckSpawnRequested(at, Quaternion.identity, false, puck => ball = puck));
            Aim(pitch, from);
            yield return new WaitForSeconds(0.5f);
            if (!ball) yield break;

            yield return Follow(ball, seconds + 1.2f, passed =>
            {
                float part = Mathf.Clamp01(passed / seconds);
                Aim(pitch - lift * part, Mathf.Lerp(from, to, part));
            });
            Aim(pitch, 0f);
            input.BladeAngleInput.ServerValue = 0;
        }

        /// <summary>Tells everything a ball touches for some seconds.</summary>
        public static IEnumerator Follow(Puck ball, float seconds, System.Action<float> everyStep = null)
        {
            float start = Time.fixedTime;
            var contacts = ball.gameObject.AddComponent<Contacts>();
            string last = "";
            var story = new List<string>();
            while (Time.fixedTime < start + seconds)
            {
                everyStep?.Invoke(Time.fixedTime - start);
                yield return new WaitForFixedUpdate();
                if (!ball) break;
                string now = (ball.TryGetComponent<Flight>(out var flight) && flight.IsLive(5f) ? "LIVE " : "") + contacts.Take(), same = System.Text.RegularExpressions.Regex.Replace(now, @"\([-\d.,ms]+\)", "");
                if (same != last) story.Add($"{Time.fixedTime - start:F3} ({ball.Rigidbody.position.x:F1}, {ball.Rigidbody.position.z:F1}) y={ball.Rigidbody.position.y - Radius - FloorY:F2} v={ball.Rigidbody.linearVelocity.ToString("F1")} {now}");
                last = same;
            }
            if (contacts) Object.Destroy(contacts);
            Log.Info("story: " + string.Join(" | ", story));
        }
    }
}
