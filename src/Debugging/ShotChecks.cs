using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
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
        private const float Leeway = 0.005f, Unsure = 0.01f;

        private static float FloorY => Arena.FloorY;

        private sealed class Track
        {
            public Vector3 At, Speed;
            public float CourtAt = -1f, CourtBefore = -1f;     // the last time, and the last one that was not just now
            public readonly Queue<float> JustNow = new Queue<float>();
            public string Court = "";
            public float Rise, RiseBefore;      // how high since it was on the floor, now and a step ago
            public Contacts Contacts;
            // When it was last at whose stick, and when that last changed the way it flies.
            public readonly Dictionary<Player, float> Sticks = new Dictionary<Player, float>(), Felt = new Dictionary<Player, float>();
            public Player Holder;
            public float HeldSince, CaughtAt = -1f;
            public readonly HashSet<Player> FromUp = new HashSet<Player>();
            // To whose sticks, or the ball on them, it came as a shot, when it last did and whose shot it was.
            public readonly Dictionary<Player, (float At, bool Sure, List<Player> Of)> Glances = new Dictionary<Player, (float, bool, List<Player>)>();
            // Whose shot it was, and for whom, when it last came down to the floor.
            public readonly Dictionary<Player, (bool Sure, List<Player> Of)> Landed = new Dictionary<Player, (bool, List<Player>)>();
            public float LandedAt = -1f;
            public readonly List<string> Said = new List<string>();     // what Unity reported lately

            public void StickOn(Player player, float height, bool felt)
            {
                float now = Time.fixedTime;
                if (GameModes.Selected is DodgeballGameMode mode && mode.IsOut(player)) return;
                if (player != Holder || now - Sticks[player] > 0.1f) HeldSince = now;
                Holder = player;
                if (height > 0.15f) FromUp.Add(player); else FromUp.Remove(player);
                Sticks[player] = now;
                if (felt) Felt[player] = now;
                if (now - HeldSince < 0.49f) return;
                CaughtAt = now;
                Glances.Clear();
            }

            /// <summary>Within a step or two there is no telling from outside what came first, or how high it was at the most.</summary>
            public bool Unsure => JustNow.Count > 0 || Mathf.Abs(RiseBefore - Flight.Lift) < ShotChecks.Unsure;

            /// <summary>
            /// Whose shot in the air it is for this player. Whoever is hit in the very step they shoot may have shot or not, and
            /// Unity also reports a stick that the ball only flies past: surely leaves those out.
            /// </summary>
            public List<Player> ShotOf(Player target, bool surely)
            {
                float When(KeyValuePair<Player, float> stick) => !surely ? stick.Value : Felt.TryGetValue(stick.Key, out float felt) ? felt : -2f;
                bool Clean(KeyValuePair<Player, float> stick) => CourtBefore <= When(stick) + (FromUp.Contains(stick.Key) ? 0f : Leeway);
                bool WentOut(KeyValuePair<Player, float> stick) => surely && outAt.TryGetValue(stick.Key.NetworkObjectId, out float at) && Mathf.Abs(at - stick.Value) < 0.015f;
                if (RiseBefore < Flight.Lift && !Unsure) return new List<Player>();
                return Sticks.Where(s => s.Key && s.Key.Team != target.Team && Clean(s) && !WentOut(s) && (s.Key == Holder || CaughtAt < s.Value)).Select(s => s.Key).ToList();
            }

            /// <summary>It comes down to the floor.</summary>
            public void Land()
            {
                Landed.Clear();
                LandedAt = Time.fixedTime;
                foreach (var player in PlayerRegistry.GetPlayers())
                    if (player && ShotOf(player, false) is List<Player> of && of.Count > 0) Landed[player] = (!Unsure && ShotOf(player, true).Count > 0, of);
            }

            /// <summary>It is at this player's stick, or at the ball on it.</summary>
            public void Glance(Player player, bool felt)
            {
                if (GameModes.Selected is DodgeballGameMode mode && mode.IsOut(player)) return;
                if (!felt && Glances.TryGetValue(player, out var before) && before.Sure && Time.fixedTime - before.At <= Flight.Rebound) return;
                var of = ShotOf(player, false);
                bool sure = felt && !Unsure && ShotOf(player, true).Count > 0;
                // It still is a shot when it came down right in front of them.
                float down = Time.fixedTime - LandedAt;
                if (!sure && down <= Flight.Approach + 0.015f && Landed.TryGetValue(player, out var landed)) (sure, of) = (felt && landed.Sure && down <= Flight.Approach - 0.015f, landed.Of);
                if (of.Count > 0) Glances[player] = (Time.fixedTime, sure, of);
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
            listener.Subscribe<PuckTouched>(touch =>
            {
                if (!touch.IsStick || !touch.Puck || !touch.Player) return;
                var track = TrackOf(touch.Puck);
                // Whether it felt that shows after the step.
                track.Glance(touch.Player, false);
                track.StickOn(touch.Player, Height(touch.Puck), false);
            });
            Wire.Happened += happening =>
            {
                if (happening.What == Happening.Revived) revived[happening.Subject] = Time.fixedTime;
                if (happening.What == Happening.Hit) outAt[happening.Subject] = Time.fixedTime;
                if (happening.What == Happening.Hit || happening.What == Happening.HarmlessHit) hits.Add(happening);
            };
            PhysicsManager.OnAfterSimulate += Look;
        }

        public static void Sum() => Log.Info($"shots: {good} hits in the air, {wrong} hits after a bounce, {harmless} harmless after a bounce, {missed} harmless but in the air, {ties} that bounced as they hit, within 0.01 s");

        /// <summary>A throw that was made up (<see cref="Flight.Throw"/>) begins with the next step, and so does the stick's part in it.</summary>
        public static void Thrown(Puck ball, Player player)
        {
            if (watching)
            {
                var track = TrackOf(ball);
                track.Sticks[player] = track.Felt[player] = Time.fixedTime + Time.fixedDeltaTime;
            }
            if (ball.TryGetComponent<Truth>(out var truth)) truth.ThrownAt = Time.fixedTime;
        }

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
                string met = Met(ball, track, at, speed, step, balls, out var other);
                // The ball on somebody's stick is as good as the stick.
                var carrier = other && GameModes.Selected is DodgeballGameMode mode ? Flight.CarrierOf(other, mode) : null;
                if (carrier) met = null;
                // Within a step or two there is no telling from outside what came first.
                while (track.JustNow.Count > 0 && track.JustNow.Peek() < Time.fixedTime - 1.5f * step) track.CourtBefore = track.JustNow.Dequeue();
                track.RiseBefore = track.Rise;
                if (met == "floor") { if (Time.fixedTime - track.CourtAt > 0.025f) track.Land(); }
                else if (met != null) track.Landed.Clear();
                bool felt = Jolt(track.Speed, speed, step) != Vector3.zero;
                if (carrier) track.Glance(carrier, true);
                foreach (var player in PlayerRegistry.GetPlayers())
                    if (player && player.Stick && ball.CollisionReporter.IsTouching(player.Stick.gameObject)) track.Glance(player, felt);
                track.Rise = met == "floor" ? 0f : Mathf.Max(track.Rise, Height(ball));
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
                    if (player && player.Stick && ball.CollisionReporter.IsTouching(player.Stick.gameObject)) track.StickOn(player, Height(ball), felt);
            }
            foreach (var ball in balls)
            {
                tracks[ball].At = ball.Rigidbody.position;
                tracks[ball].Speed = ball.Rigidbody.linearVelocity;
            }
            foreach (var hit in hits) Judge(hit, balls);
            hits.Clear();
        }

        /// <summary>How something changed the way it flies in this step, or zero if nothing did.</summary>
        private static Vector3 Jolt(Vector3 was, Vector3 becomes, float step)
        {
            var jolt = becomes - was - Physics.gravity * step;
            return jolt.magnitude > 0.3f + 0.01f * becomes.magnitude ? jolt : Vector3.zero;
        }

        /// <summary>What it came off or lies against, going by how it moves.</summary>
        private static string Met(Puck ball, Track before, Vector3 at, Vector3 speed, float step, List<Puck> balls, out Puck otherBall)
        {
            otherBall = null;
            // Right at a surface, or turned round where it can have been there within this step.
            bool Off(float was, float gap, float into, float outOf) =>
                gap < 0.003f || (into > 0.3f && outOf > 0f && (gap < outOf * step + 0.01f || was < into * step + 0.01f));
            if (Off(before.At.y - Radius - FloorY, at.y - Radius - FloorY, -before.Speed.y, speed.y)) return "floor";
            float side = Mathf.Sign(at.x), end = Mathf.Sign(at.z);
            var corner = Arena.OnFloor(side * Court.HalfWidth, end * Court.HalfLength);
            float x = corner.x * side - Radius, z = corner.z * end - Radius;
            if (Off(x - before.At.x * side, x - at.x * side, before.Speed.x * side, -speed.x * side)) return "side wall";
            if (Off(z - before.At.z * end, z - at.z * end, before.Speed.z * end, -speed.z * end)) return "end wall";
            var jolt = Jolt(before.Speed, speed, step);
            bool jolted = jolt != Vector3.zero;
            if (jolted && Mathf.Abs(at.x) < 2.2f && Mathf.Abs(Mathf.Abs(Arena.ToCourt(at).z) - 40.5f) < 2f) return "goal";
            foreach (var other in balls)
            {
                if (other == ball) continue;
                otherBall = other;
                var otherBefore = TrackOf(other);
                var between = before.At - otherBefore.At;
                float was = between.magnitude - 2f * Radius, apart = Vector3.Distance(at, other.Rigidbody.position) - 2f * Radius;
                var otherSpeed = other.Rigidbody.linearVelocity;
                float closing = (speed - otherSpeed).magnitude;
                // When the physics looks a step ahead they turn round before they get to each other.
                bool ahead = was < (before.Speed - otherBefore.Speed).magnitude * step + 0.01f && Vector3.Angle(jolt, between) < 45f;
                // They push each other opposite ways. Two that come off the same stick or body go the same way,
                // and one that only flies past another, or brushes past it, goes on as it was.
                if ((apart < 0.003f && closing < 1f) || (Vector3.Dot(jolt, Jolt(otherBefore.Speed, otherSpeed, step)) < 0f && (ahead || apart < closing * step + 0.01f))) return "ball";
            }
            otherBall = null;
            return null;
        }

        private static void Judge(GameEvent hit, List<Puck> balls)
        {
            var ball = balls.OrderBy(b => Vector3.Distance(b.Rigidbody.position, hit.Where)).FirstOrDefault();
            var target = Find(hit.Subject);
            if (!ball || !target || Managers.Game.Phase != GamePhase.Play && hit.What == Happening.HarmlessHit) return;
            var track = tracks[ball];
            float now = Time.fixedTime;
            bool tie = track.Unsure;
            var of = track.ShotOf(target, hit.What == Happening.HarmlessHit);
            // It came off their own stick just now: the same shot, whatever else it touched since.
            float since = track.Glances.TryGetValue(target, out var glance) ? now - glance.At : float.MaxValue;
            string story = $"{Name(target)} at {hit.Where.ToString("F2")}, {track.Court} {now - track.CourtAt:F3} s ago, {track.RiseBefore:F2} m up since, sticks "
                + string.Join(" ", track.Sticks.Where(s => s.Key && now - s.Value < 5f).Select(s => $"{Name(s.Key)} {now - s.Value:F3}"
                    + (outAt.TryGetValue(s.Key.NetworkObjectId, out float wentOut) ? $" (out {wentOut - s.Value:F3} after)" : "")))
                + (since < 5f ? $", at their stick as a shot {since:F3} s ago" : "");
            if (hit.What == Happening.Hit)
            {
                var shooter = Find(hit.Other);
                bool again = since <= Flight.Rebound + 0.015f && glance.Of.Contains(shooter);
                if (shooter && (of.Contains(shooter) || again))
                {
                    if (tie && !again) ties++;
                    else good++;
                    if (again && track.CourtAt > glance.At) Log.Info("off their own stick and the " + track.Court + ": " + story);
                    else if (again && of.Count == 0) Log.Info("off the floor and their own stick: " + story);
                }
                else
                {
                    wrong++;
                    Log.Info($"WRONG: {Name(shooter)} put out {story}{string.Concat(track.Said)}");
                }
                return;
            }
            bool protectedStill = revived.TryGetValue(hit.Subject, out float back) && now - back < 3f;
            bool still = since <= Flight.Rebound + 0.015f, surely = still && glance.Sure && since <= Flight.Rebound - 0.015f;
            if (!protectedStill && (of.Count > 0 || still))
            {
                if (tie && !surely || of.Count == 0 && !surely)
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
                from.x = Mathf.Clamp(from.x, Arena.OnFloor(-21f, 0f).x, Arena.OnFloor(21f, 0f).x);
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
                        float wallSide = Mathf.Sign(body.x + 0.01f), wall = Arena.OnFloor(wallSide * Court.HalfWidth, 0f).x - wallSide * Radius;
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
                Thrown(ball, shooter);
            }
            Log.Info("storm over");
        }

        private static Vector3 Arc(Puck ball, Vector3 way, float pace) => TestBotBrain.Arc(ball, way, way.magnitude / pace);

        /// <summary>The player swings a real stick at a ball in front of them. Says what the ball touches from then on.</summary>
        public static IEnumerator Swing(Player player, float pitch, float from, float to, float seconds, int blade, Vector3 place, float lift)
        {
            if (!player.PlayerBody)
            {
                Log.Info("story: nobody there to swing a stick");
                yield break;
            }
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

        /// <summary>On a ball: whether a stick and the floor really touched it in a step.</summary>
        internal sealed class Touches : MonoBehaviour
        {
            public bool Stick, Floor, Other;

            public bool Any => Stick || Floor || Other;
            public string Say() => string.Join(" and ", new[] { Stick ? "a stick" : null, Floor ? "the floor" : null, Other ? "something else" : null }.Where(what => what != null));
            public void Forget() => Stick = Floor = Other = false;

            private void OnCollisionEnter(Collision collision) => Note(collision);
            private void OnCollisionStay(Collision collision) => Note(collision);

            private void Note(Collision collision)
            {
                if (!Flight.Reaches(collision, out _)) return;
                if (collision.gameObject.GetComponent<Stick>()) Stick = true;
                else if (collision.collider.gameObject.layer == LayerMask.NameToLayer("Ice")) Floor = true;
                else Other = true;
            }
        }

        /// <summary>
        /// The player shoots with a real stick for some seconds, every time a bit differently, at a ball that
        /// lies in front of them or comes down there. One line for each: what it does after the stick let go,
        /// and whether it is still a shot then.
        /// </summary>
        public static IEnumerator Shots(Player player, float seconds, int seed)
        {
            var random = new System.Random(seed);
            float Any(float from, float to) => from + (float)random.NextDouble() * (to - from);
            var input = player.PlayerInput;
            void Aim(float down, float yaw) => input.StickRaycastOriginAngleInput.ServerValue = VectorMath.Vector2Clamp(new Vector2(down, yaw), input.MinimumStickRaycastOriginAngle, input.MaximumStickRaycastOriginAngle);
            for (float until = Time.time + seconds; Time.time < until;)
            {
                if (!player || !player.PlayerBody) yield break;
                var body = player.PlayerBody.transform;
                float pitch = Any(35f, 58f), side = random.Next(2) * 2 - 1, from = -side * Any(25f, 70f), to = side * Any(25f, 70f), swing = Any(0.08f, 0.35f), lift = random.Next(2) == 0 ? 0f : Any(-15f, 25f);
                float above = random.Next(3) == 0 ? Any(0.05f, 0.9f) : 0f;
                input.BladeAngleInput.ServerValue = (sbyte)random.Next(-4, 5);
                Aim(pitch - 25f, from);
                yield return new WaitForSeconds(0.3f);
                Puck ball = null;
                var at = body.TransformPoint(new Vector3(Any(-0.3f, 0.3f), 0f, Any(1.3f, 2f)));
                at.y = Radius + FloorY + above;
                EventManager.Trigger(new PuckSpawnRequested(at, Quaternion.identity, false, puck => ball = puck));
                Aim(pitch, from);
                yield return new WaitForSeconds(above > 0f ? 0.05f : 0.3f);
                if (!ball || !ball.TryGetComponent<Flight>(out var flight)) continue;
                var touches = ball.gameObject.AddComponent<Touches>();
                float start = Time.fixedTime, stickAt = -1f, stickHeight = 0f, top = 0f, low = 0f, rise = 0f;
                int floors = 0;
                bool liveAfter = false, wasFloor = false;
                Vector3 left = Vector3.zero;
                var after = new StringBuilder();
                while (Time.fixedTime < start + swing + 1.1f)
                {
                    float part = Mathf.Clamp01((Time.fixedTime - start) / swing);
                    Aim(pitch - lift * part, Mathf.Lerp(from, to, part));
                    yield return new WaitForFixedUpdate();
                    if (!ball || touches.Other) break;
                    float now = Time.fixedTime, height = Height(ball);
                    rise = touches.Floor ? 0f : Mathf.Max(rise, height);
                    if (touches.Stick)
                    {
                        stickAt = now;
                        stickHeight = height;
                        left = ball.Rigidbody.linearVelocity;
                        floors = 0;
                        low = 0f;
                        liveAfter = false;
                        after.Clear();
                    }
                    else if (stickAt >= 0f)
                    {
                        if (touches.Floor && !wasFloor && floors++ < 4)
                            after.Append($" floor +{(now - stickAt) * 1000f:F0}ms at {-ball.VelocityBeforeCollisions.y:F1} m/s up {ball.Rigidbody.linearVelocity.y:F1}{(flight.IsSomebodys ? " STILL" : "")}");
                        if (flight.IsLive(5f))
                        {
                            liveAfter |= floors > 0;
                            if (rise < Flight.Lift - Unsure) low += ball.Rigidbody.linearVelocity.magnitude * Time.fixedDeltaTime;
                        }
                        top = Mathf.Max(top, height);
                    }
                    wasFloor = touches.Floor;
                    touches.Stick = touches.Floor = false;
                }
                if (touches) Object.Destroy(touches);
                if (stickAt >= 0f && left.magnitude > 5f)
                    Log.Info($"shot: from {above:F2} left at {stickHeight:F2} doing {left.magnitude:F1} up {left.y:F1}, top {top:F2},{(floors == 0 ? " no floor" : after.ToString())}{(liveAfter ? " LIVE AFTER" : "")}{(low > 0f ? $" LIVE LOW for {low:F1} m" : "")}");
                if (ball) EventManager.Trigger(new PuckDespawnRequested(ball));
            }
            Aim(45f, 0f);
            input.BladeAngleInput.ServerValue = 0;
            Log.Info("shots over");
        }

        /// <summary>On a ball: everything it really touches, in the order that happens.</summary>
        private sealed class Way : MonoBehaviour
        {
            public Player Of;
            // How high it was, how high it had been since the floor, and how fast it went on.
            public readonly List<(char Thing, float When, float Height, float Rise, float Speed)> Met = new List<(char, float, float, float, float)>();
            /// <summary>How far the first other ball it met was from their blade.</summary>
            public float OffBlade = -1f;
            private float rise;
            private bool floor;

            private void OnCollisionEnter(Collision collision) => Note(collision);
            private void OnCollisionStay(Collision collision) => Note(collision);

            private void Note(Collision collision)
            {
                if (!Flight.Reaches(collision, out float when)) return;
                // A capital is somebody else's. An x is another ball it flew past so close that they touched, without a knock.
                char thing = collision.gameObject.TryGetComponent<Stick>(out var stick) ? (stick.Player == Of ? 's' : 'S')
                    : collision.gameObject.TryGetComponent<PlayerBody>(out var body) ? (body.Player == Of ? 'b' : 'B')
                    : collision.gameObject.TryGetComponent<Puck>(out _) ? (collision.impulse.magnitude > 1e-4f ? 'o' : 'x') : collision.collider.gameObject.layer == LayerMask.NameToLayer("Ice") ? 'f' : 'w';
                floor |= thing == 'f';
                if (thing == 'o' && Of.Stick && OffBlade < 0f) OffBlade = Vector3.Distance(Of.Stick.BladeHandlePosition, collision.transform.position);
                Met.Add((thing, Time.fixedTime + when, Height(GetComponent<Puck>()), rise, GetComponent<Rigidbody>().linearVelocity.magnitude));
            }

            public void StepOver()
            {
                rise = floor ? 0f : Mathf.Max(rise, Height(GetComponent<Puck>()));
                floor = false;
            }

            /// <summary>Touches of the same thing are one as long as nothing else and no more than this lies between them.</summary>
            public string Told(float from)
            {
                var said = new StringBuilder();
                var all = Met.OrderBy(m => m.When).ToList();
                for (int i = 0; i < all.Count;)
                {
                    int last = i;
                    while (last + 1 < all.Count && all[last + 1].Thing == all[i].Thing && all[last + 1].When - all[last].When < 0.03f) last++;
                    said.Append($" {all[i].Thing}:{(all[i].When - from) * 1000f:F0}:{(all[last].When - from) * 1000f:F0}:{last - i + 1}:{all[i].Height:F2}:{all[i].Rise:F2}:{all[last].Speed:F1}");
                    i = last + 1;
                }
                return said.ToString();
            }
        }

        /// <summary>On a ball: everything it touched lately and whose it was, for <see cref="Paths"/>.</summary>
        private sealed class Trace : MonoBehaviour
        {
            private readonly List<(string What, float From, float To, float Height, float Rise)> met = new List<(string, float, float, float, float)>();
            private float rise;
            private bool floor;

            private void OnCollisionEnter(Collision collision) => Note(collision);
            private void OnCollisionStay(Collision collision) => Note(collision);

            private void Note(Collision collision)
            {
                if (!Flight.Reaches(collision, out float when)) return;
                string what = collision.gameObject.TryGetComponent<Stick>(out var stick) ? "stick/" + Name(stick.Player).Replace(' ', '/')
                    : collision.gameObject.TryGetComponent<PlayerBody>(out var body) ? "body/" + Name(body.Player).Replace(' ', '/')
                    : collision.gameObject.TryGetComponent<Puck>(out _) ? "ball" : collision.collider.gameObject.layer == LayerMask.NameToLayer("Ice") ? "floor" : "wall";
                floor |= what == "floor";
                Add(what, Time.fixedTime + when);
            }

            public void Add(string what, float when)
            {
                int same = met.FindLastIndex(m => m.What == what);
                // The same thing a moment ago, with nothing in between.
                if (same >= 0 && same == met.Count - 1 && when - met[same].To < 0.05f) met[same] = (what, met[same].From, when, met[same].Height, met[same].Rise);
                else met.Add((what, when, when, Height(GetComponent<Puck>()), rise));
                if (met.Count > 40) met.RemoveAt(0);
            }

            public void StepOver()
            {
                rise = floor ? 0f : Mathf.Max(rise, Height(GetComponent<Puck>()));
                floor = false;
            }

            public string Told(float seconds) => string.Join(" ", met.Where(m => m.To > Time.fixedTime - seconds).OrderBy(m => m.From)
                .Select(m => $"{m.What}:{(m.From - Time.fixedTime) * 1000f:F0}:{(m.To - Time.fixedTime) * 1000f:F0}:{m.Height:F2}:{m.Rise:F2}"));
        }

        /// <summary>For some seconds: each time a ball gets to somebody, everything it touched in the seconds before that and what was made of it.</summary>
        public static IEnumerator Paths(float seconds)
        {
            Trace On(Puck ball) => ball.TryGetComponent<Trace>(out var trace) ? trace : ball.gameObject.AddComponent<Trace>();
            void Say(Puck ball, Player who, Player shooter)
            {
                var mode = GameModes.Selected as DodgeballGameMode;
                Log.Info($"path: {Name(who)} {(shooter ? "OUT" : "harmless")} {Managers.Game.Phase} {ball.VelocityBeforeCollisions.magnitude:F1} m/s | {On(ball).Told(3f)}");
            }
            void Thrown(PuckTouched touch)
            {
                // Bots throw without touching it.
                if (touch.IsStick && touch.Puck && touch.Player && touch.Player.IsBot) On(touch.Puck).Add("touch/" + Name(touch.Player).Replace(' ', '/'), Time.fixedTime);
            }
            var listening = new EventListener();
            listening.Subscribe<PuckTouched>(Thrown);
            DodgeballGameMode.Judged += Say;
            for (float until = Time.time + seconds; Time.time < until;)
            {
                yield return new WaitForFixedUpdate();
                foreach (var ball in PuckRegistry.GetPucks())
                    if (ball && !ball.IsReplay) On(ball).StepOver();
            }
            DodgeballGameMode.Judged -= Say;
            listening.Dispose();
            foreach (var ball in PuckRegistry.GetPucks())
                if (ball && ball.TryGetComponent<Trace>(out var trace)) Object.Destroy(trace);
            Log.Info("paths over");
        }

        /// <summary>On the floor, right in front of their blade.</summary>
        public static Vector3 AtBlade(Player player)
        {
            var blade = player.Stick.BladeHandlePosition;
            var at = blade + Vector3.ProjectOnPlane(blade - player.PlayerBody.transform.position, Vector3.up).normalized * (Radius + 0.35f);
            at.y = Radius + FloorY;
            return at;
        }

        /// <summary>
        /// Shots of the other team at the player, who has a real stick in front of them, every time held or
        /// moved differently. One line for each: what the ball touched on its way, in ms from the shot, and
        /// what was made of it when it got to the player.
        /// </summary>
        public static IEnumerator Block(Player player, float seconds, int seed, float carrying)
        {
            var random = new System.Random(seed);
            float Any(float from, float to) => from + (float)random.NextDouble() * (to - from);
            bool Often(float part) => random.NextDouble() < part;
            if (!player.PlayerBody) yield break;
            var home = player.PlayerBody.transform.position;
            var input = player.PlayerInput;
            void Aim(float down, float yaw) => input.StickRaycastOriginAngleInput.ServerValue = VectorMath.Vector2Clamp(new Vector2(down, yaw), input.MinimumStickRaycastOriginAngle, input.MaximumStickRaycastOriginAngle);
            for (float until = Time.time + seconds; Time.time < until;)
            {
                var shooter = PlayerRegistry.GetPlayers().FirstOrDefault(p => p && p.PlayerBody && p.Team != player.Team && PlayerUtils.IsPlayingTeam(p.Team));
                if (!player || !player.PlayerBody || !player.Stick || !shooter) yield break;
                var body = player.PlayerBody.transform;
                // Mostly with the blade on the floor, as people hold it, or else raised to meet the ball.
                bool onFloor = Often(0.6f), carries = onFloor && Often(carrying), moves = !carries && Often(0.5f), glides = !carries && Often(0.4f);
                float down = onFloor ? Any(42f, 64f) : Any(-10f, 40f), yaw = Any(-45f, 45f), sweep = Any(0.1f, 0.4f);
                float downTo = !moves ? down : onFloor ? Any(42f, 64f) : Any(-10f, 40f), yawTo = moves ? Any(-55f, 55f) : yaw;
                input.BladeAngleInput.ServerValue = (sbyte)random.Next(-4, 5);
                Aim(down, yaw);
                yield return new WaitForSeconds(0.35f);
                if (!player || !player.PlayerBody || !player.Stick) yield break;

                Puck ball = null, own = null;
                if (carries)
                {
                    // A ball of their own on the stick, as people have who are about to shoot.
                    EventManager.Trigger(new PuckSpawnRequested(AtBlade(player), Quaternion.identity, false, puck => own = puck));
                    yield return new WaitForSeconds(0.25f);
                }
                // Half of them as the bots shoot: from the floor, at the middle of the body.
                bool asBots = Often(0.5f), atStick = !asBots && Often(0.7f);
                var from = body.position + Quaternion.AngleAxis(Any(-20f, 20f), Vector3.up) * body.forward * (asBots ? Any(5f, 20f) : Any(3f, 12f));
                from.x = Mathf.Clamp(from.x, Arena.OnFloor(1f - Court.HalfWidth, 0f).x, Arena.OnFloor(Court.HalfWidth - 1f, 0f).x);
                from.y = asBots || Often(0.3f) ? Radius + FloorY : Any(0.4f, 1.6f);
                EventManager.Trigger(new PuckSpawnRequested(from, Quaternion.identity, false, puck => ball = puck));
                if (!ball) continue;
                bool atBall = own && Often(0.5f);
                var aim = atBall ? own.transform.position + new Vector3(Any(-0.2f, 0.2f), Any(0f, 0.5f), 0f) : atStick ? Vector3.Lerp(player.Stick.BladeHandlePosition, player.Stick.ShaftHandlePosition, Any(0f, 0.7f)) + new Vector3(Any(-0.2f, 0.2f), Any(-0.1f, 0.3f), 0f)
                    : body.position + new Vector3(Any(-0.4f, 0.4f), 0.9f, 0f);
                float pace = asBots ? Any(17f, 24f) : Any(10f, 27f), time = (aim - from).magnitude / pace;
                var glide = Vector3.zero;
                if (glides)
                {
                    // Always back towards where they stood at first.
                    glide = Vector3.ClampMagnitude(home + new Vector3(Any(-3f, 3f), 0f, Any(-3f, 3f)) - body.position, 3f).normalized * Any(2f, 7f);
                    player.PlayerBody.Rigidbody.linearVelocity = glide;
                    if (asBots) aim += glide * time;
                }
                var way = Vector3.ClampMagnitude(Arc(ball, aim - from, pace), 29f);
                float start = Time.fixedTime, sweepAt = start + time - Any(0f, sweep);
                Flight.Throw(ball, shooter, way);
                var path = ball.gameObject.AddComponent<Way>();
                path.Of = player;
                string judged = "";
                void Hear(Puck puck, Player who, Player thrower)
                {
                    if (puck == ball && who == player) judged += $" {(Time.fixedTime - start) * 1000f:F0}:{(thrower ? "OUT" : "harmless")}";
                }
                DodgeballGameMode.Judged += Hear;
                for (float end = start + time + 1.5f, gone = 0f; Time.fixedTime < end;)
                {
                    yield return new WaitForFixedUpdate();
                    if (!ball || !player || !player.PlayerBody) break;
                    path.StepOver();
                    float part = Mathf.Clamp01((Time.fixedTime - sweepAt) / sweep);
                    Aim(Mathf.Lerp(down, downTo, part), Mathf.Lerp(yaw, yawTo, part));
                    // Until a moment after it got to them, or until it is clearly on its way elsewhere.
                    if (path.Met.Any(m => m.Thing == 'b')) end = Mathf.Min(end, Time.fixedTime + 0.05f);
                    var apart = Vector3.ProjectOnPlane(ball.transform.position - body.position, Vector3.up);
                    bool leaves = Time.fixedTime > start + 0.1f && apart.magnitude > 1.2f && Vector3.Dot(apart, ball.Rigidbody.linearVelocity - player.PlayerBody.Rigidbody.linearVelocity) > 0f;
                    gone = leaves ? gone + Time.fixedDeltaTime : 0f;
                    if (gone > 0.25f) break;
                }
                DodgeballGameMode.Judged -= Hear;
                if (ball)
                {
                    if (path.Met.Any(m => m.Thing == 'b'))
                        Log.Info($"block: {Name(player)} {(asBots ? "bot's" : atStick ? "at the stick" : "at the body")} from {(from - body.position).magnitude:F0} m, {from.y - Radius - FloorY:F2} up, doing {way.magnitude:F1}, {(carries ? "with a ball" : onFloor ? "blade on the floor" : "raised")} {down:F0},{yaw:F0}{(moves ? $" to {downTo:F0},{yawTo:F0} in {sweep:F2}" : "")}{(glides ? $", gliding {glide.magnitude:F0}" : "")}{(path.OffBlade >= 0f ? $", that ball {path.OffBlade:F2} from the blade" : "")} |{path.Told(start)} |{judged}");
                    EventManager.Trigger(new PuckDespawnRequested(ball));
                }
                if (own) EventManager.Trigger(new PuckDespawnRequested(own));
            }
            Aim(45f, 0f);
            input.BladeAngleInput.ServerValue = 0;
            Log.Info("block over");
        }

        /// <summary>On a ball: what it really knocked against, for <see cref="Listen"/>.</summary>
        private sealed class Truth : MonoBehaviour
        {
            public struct Knock { public Surface Surface; public float When, Hard; }
            public readonly List<Knock> Real = new List<Knock>();
            public readonly List<Knock> Told = new List<Knock>();
            public readonly List<float> Touched = new List<float>();
            public readonly List<(float When, Vector3 Velocity)> Steps = new List<(float, Vector3)>();
            public float ThrownAt = -1f;
            public Vector3 SentAt, SentSpeed;
            public Knocks Ears;

            private void OnCollisionEnter(Collision collision)
            {
                Touched.Add(Time.fixedTime);
                // A made-up throw changes the ball's speed in the same step.
                if (!Flight.Reaches(collision, out _) || collision.contactCount == 0 || Time.fixedTime - ThrownAt < 0.025f) return;
                string layer = LayerMask.LayerToName(collision.collider.gameObject.layer);
                var surface = collision.gameObject.GetComponent<Stick>() ? Surface.Stick : collision.gameObject.GetComponent<PlayerBody>() ? Surface.Body
                    : layer == "Ice" ? Surface.Floor : layer == "Puck" ? Surface.Ball : layer == "Goal Post" ? Surface.Post : layer == "Goal Net" ? Surface.Net : Surface.Wall;
                Real.Add(new Knock { Surface = surface, When = Time.fixedTime, Hard = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal)) });
            }
        }

        /// <summary>
        /// Whether a client would hear every knock, and against what. It goes by every so many updates of the
        /// balls, as somebody far away gets them, and is compared with the collisions there really were.
        /// </summary>
        public static IEnumerator Listen(float seconds, int everySoMany)
        {
            var ears = new Dictionary<Puck, Truth>();
            var score = new Dictionary<string, int>();
            var stories = new List<string>();
            void Count(string what) => score[what] = (score.TryGetValue(what, out int n) ? n : 0) + 1;
            int step = 0;
            float until = Time.time + seconds, slack = 0.05f + 0.01f * everySoMany;
            void Look(float _)
            {
                step++;
                foreach (var ball in PuckRegistry.GetPucks())
                {
                    if (!ball || ball.IsReplay) continue;
                    if (!ears.TryGetValue(ball, out var truth) || !truth)
                    {
                        var made = ears[ball] = truth = ball.gameObject.AddComponent<Truth>();
                        truth.Ears = new Knocks(ball, (surface, place, hard) =>
                        {
                            made.Told.Add(new Truth.Knock { Surface = surface, When = Time.fixedTime, Hard = hard });
                            // Nothing began to touch it, and nobody threw it.
                            if (Time.fixedTime - made.ThrownAt < 0.1f || made.Touched.Any(when => when > Time.fixedTime - slack - 0.03f)) return;
                            Count("Nothing hard as " + surface);
                            stories.Add($"nothing, but heard {surface} {hard:F1}, speed before it" + string.Concat(made.Steps.Skip(Mathf.Max(0, made.Steps.Count - 5)).Select(s => " " + s.Velocity.ToString("F1"))));
                        });
                    }
                    truth.Steps.Add((Time.fixedTime, ball.Rigidbody.linearVelocity));
                    if (truth.Steps.Count > 100) truth.Steps.RemoveAt(0);
                    // As the game sends them: nothing as long as it lies still.
                    if (step % everySoMany == 0 && ((ball.Rigidbody.position - truth.SentAt).magnitude > 0.002f || (ball.Rigidbody.linearVelocity - truth.SentSpeed).magnitude > 0.02f))
                    {
                        (truth.SentAt, truth.SentSpeed) = (ball.Rigidbody.position, ball.Rigidbody.linearVelocity);
                        truth.Ears.Moved(ball.Rigidbody.position, ball.Rigidbody.linearVelocity, Time.fixedTimeAsDouble);
                    }
                    truth.Ears.Tick();
                }
            }
            PhysicsManager.OnAfterSimulate += Look;
            while (Time.time < until)
            {
                yield return new WaitForSeconds(0.25f);
                foreach (var truth in ears.Values.Where(t => t))
                {
                    // Of everything within a tenth of a second the hardest, as the game does it.
                    while (truth.Real.Count > 0 && truth.Real[0].When < Time.fixedTime - 0.4f)
                    {
                        var real = truth.Real.Where(k => k.When - truth.Real[0].When < 0.1f).OrderByDescending(k => k.Hard).First();
                        float first = truth.Real[0].When;
                        truth.Real.RemoveAll(k => k.When - first < 0.1f);
                        if (real.Hard < 2f) continue;
                        string size = real.Hard < 5f ? " soft" : " hard";
                        int match = truth.Told.FindIndex(k => k.Surface == real.Surface && Mathf.Abs(k.When - real.When) < slack);
                        int other = truth.Told.FindIndex(k => Mathf.Abs(k.When - real.When) < slack);
                        Count(real.Surface + size + (match >= 0 ? " right" : other >= 0 ? " as " + truth.Told[other].Surface : " unheard"));
                        if (match < 0) stories.Add($"{real.Surface} {real.Hard:F1}{(other >= 0 ? " as " + truth.Told[other].Surface : "")}, speed around it"
                            + string.Concat(truth.Steps.Where(s => s.When > real.When - 0.025f && s.When < real.When + 0.045f).Select(s => $" {(s.When - real.When) * 1000f:F0}:{s.Velocity.ToString("F1")}"))
                            + ", heard" + string.Concat(truth.Told.Where(k => Mathf.Abs(k.When - real.When) < 0.3f).Select(k => $" {k.Surface} {k.Hard:F1} at {(k.When - real.When) * 1000f:F0}")));
                    }
                    truth.Told.RemoveAll(k => k.When < Time.fixedTime - 2f);
                    truth.Touched.RemoveAll(when => when < Time.fixedTime - 2f);
                }
            }
            PhysicsManager.OnAfterSimulate -= Look;
            foreach (var truth in ears.Values.Where(t => t)) Object.Destroy(truth);
            foreach (string story in stories.Take(60)) Log.Info("deaf: " + story);
            Log.Info("heard: " + string.Join(", ", score.OrderBy(s => s.Key).Select(s => s.Key + " " + s.Value)));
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
