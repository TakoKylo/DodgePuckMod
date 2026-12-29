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
        private const float FloorY = 0.028f, Leeway = 0.005f, Unsure = 0.01f;

        private sealed class Track
        {
            public Vector3 At, Speed;
            public float CourtAt = -1f, CourtBefore = -1f;     // the last time, and the last one that was not just now
            public readonly Queue<float> JustNow = new Queue<float>();
            public string Court = "";
            public float Rise, RiseBefore;      // how high since it was on the floor, now and a step ago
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

        /// <summary>A throw that was made up (<see cref="Flight.Throw"/>) begins with the next step, and so does the stick's part in it.</summary>
        public static void Thrown(Puck ball, Player player)
        {
            if (watching) TrackOf(ball).Sticks[player] = Time.fixedTime + Time.fixedDeltaTime;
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
                string met = Met(ball, track, at, speed, step, balls);
                // Within a step or two there is no telling from outside what came first.
                while (track.JustNow.Count > 0 && track.JustNow.Peek() < Time.fixedTime - 1.5f * step) track.CourtBefore = track.JustNow.Dequeue();
                track.RiseBefore = track.Rise;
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
                var otherBefore = TrackOf(other);
                var between = before.At - otherBefore.At;
                float was = between.magnitude - 2f * Radius, apart = Vector3.Distance(at, other.Rigidbody.position) - 2f * Radius;
                var otherSpeed = other.Rigidbody.linearVelocity;
                float closing = (speed - otherSpeed).magnitude;
                // When the physics looks a step ahead they turn round before they get to each other.
                bool ahead = was < (before.Speed - otherBefore.Speed).magnitude * step + 0.01f && Vector3.Angle(jolt, between) < 45f;
                // They push each other opposite ways. Two that come off the same stick or body go the same way,
                // and one that only flies past another goes on as it was. So do two that brush past each other,
                // but then they overlap.
                if (apart < -0.003f || (apart < 0.003f && closing < 1f) || (Vector3.Dot(jolt, Jolt(otherBefore.Speed, otherSpeed)) < 0f && (ahead || apart < closing * step + 0.01f))) return "ball";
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
            // How high it was at the most also is something the two can see a bit differently.
            bool tie = track.JustNow.Count > 0 || Mathf.Abs(track.RiseBefore - Flight.Lift) < Unsure, flew = track.RiseBefore >= Flight.Lift || tie;
            string story = $"{Name(target)} at {hit.Where.ToString("F2")}, {track.Court} {now - track.CourtAt:F3} s ago, {track.RiseBefore:F2} m up since, sticks "
                + string.Join(" ", track.Sticks.Where(s => s.Key && now - s.Value < 5f).Select(s => $"{Name(s.Key)} {now - s.Value:F3}"
                    + (outAt.TryGetValue(s.Key.NetworkObjectId, out float wentOut) ? $" (out {wentOut - s.Value:F3} after)" : "")));
            if (hit.What == Happening.Hit)
            {
                var shooter = Find(hit.Other);
                if (flew && shooter && track.Sticks.TryGetValue(shooter, out float had) && Clean(new KeyValuePair<Player, float>(shooter, had)))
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
            if (flew && !protectedStill && track.Sticks.Any(Shot))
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
        private sealed class Touches : MonoBehaviour
        {
            public bool Stick, Floor, Other;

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
