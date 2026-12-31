using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// A bot that plays volleyball. When the ball comes down on its side and nobody of its team is nearer it goes
    /// there, and plays it to somebody at the net or over it. As in dodgeball the hit itself is made up: once its
    /// stick is at the ball, that leaves it the way the bot wants. Now and then one goes wrong.
    /// </summary>
    internal sealed class VolleyBot : GymBot
    {
        private const float LookEvery = 0.1f;
        private const float HitsAt = 1.1f;          // how high the ball is, in metres, when it means to play it
        private const float Behind = 1.3f, Off = 0.4f;      // and how far away from it, more or less, so that its stick gets there
        private const float Reach = 2.3f, AtStick = 0.35f, LastChance = 0.75f;
        private const float GoesWrong = 0.14f;

        private readonly VolleyballGameMode mode;
        private readonly bool plays;
        private readonly float seed = Random.value * 100f;
        private float nextLook, nextHit, servesAt;
        private bool goes, waitedToServe;
        private Vector3 comesDown;
        private Stick stick;

        public VolleyBot(VolleyballGameMode mode, bool plays)
        {
            this.mode = mode;
            this.plays = plays;
        }

        /// <summary>What it is up to, for the test server.</summary>
        public string Say() => goes ? $"goes to {comesDown.x:F1},{comesDown.z:F1}" : "stays";

        public override void Tick(in BotContext context, BotInputDriver driver)
        {
            var me = driver.Player;
            var body = me.PlayerBody;
            if (!body || !mode.IsInitialized) return;
            var at = body.transform.position;
            int half = Court.Side(me.Team);
            if (stick != me.Stick)
            {
                stick = me.Stick;
                if (stick && plays) Leave(stick);
            }
            if (!plays)
            {
                driver.HoldFacing(at + body.transform.forward);
                Brake(me, body);
                return;
            }

            var ball = mode.InPlay;
            var goal = context.HasHomePosition ? Arena.ToCourt(context.HomePosition) : new Vector3(0f, 0f, half * mode.Field.HalfLength / 2f);
            goal += new Vector3(Mathf.Sin(Time.time * 0.5f + seed), 0f, Mathf.Sin(Time.time * 0.37f + seed)) * 0.7f;
            bool serves = ball && mode.Server == me;
            if (!serves) waitedToServe = false;
            if (serves)
            {
                if (!waitedToServe) (waitedToServe, servesAt) = (true, Time.time + Random.Range(1.2f, 2.5f));
                goal = BehindIt(Arena.ToCourt(ball.transform.position), half);
                // From behind it, or it would be in its own way.
                if (Time.time >= servesAt && AtBall(me, ball, out _) && Arena.WayOnCourt(at - ball.transform.position).z * half > 0.6f)
                {
                    Play(me, ball, half, true);
                    return;
                }
            }
            else if (ball && mode.Serving == PlayerTeam.None)
            {
                if (Time.time >= nextLook)
                {
                    nextLook = Time.time + LookEvery;
                    goes = IsMine(me, ball, half);
                }
                if (goes)
                {
                    goal = NearIt(Arena.ToCourt(at), half);
                    if (Time.time >= nextHit && AtBall(me, ball, out bool now) && now && !(mode.Course.Serve && Arena.ToCourt(ball.transform.position).y > mode.Field.OverNet))
                    {
                        nextHit = Time.time + 0.6f;
                        Play(me, ball, half, false);
                        return;
                    }
                }
            }
            else goes = false;

            Go(driver, body, goal, goes, goes ? Arena.ToWorld(comesDown) : ball ? ball.transform.position : Arena.OnFloor(0f, -half * 5f));
            HoldStick(me, body, ball && (goes || serves) ? ball : null);
        }

        /// <summary>Whether it should be the one to take the ball, and where.</summary>
        private bool IsMine(Player me, Puck ball, int half)
        {
            var court = mode.Field;
            var path = new BallPath(Arena.ToCourt(ball.Rigidbody.position), Arena.WayOnCourt(ball.Rigidbody.linearVelocity));
            // It leaves alone what the others hit out.
            var course = mode.Course;
            if (course.By != me.Team && path.Ends(court, HitsAt, course, out _, out _, out bool isOut) && isOut) return false;
            path.ComesDown(court, HitsAt, out comesDown, out _);
            if (comesDown.z * half < 0f) return false;
            float To(Player p) => Vector3.ProjectOnPlane(Arena.ToCourt(p.PlayerBody.transform.position) - comesDown, Vector3.up).magnitude;
            float mine = To(me);
            // Whoever is already on the way keeps going, unless somebody else is clearly nearer.
            return PlayerRegistry.GetPlayersByTeam(me.Team).All(p => p == me || !p.PlayerBody || To(p) > mine - (goes ? 0.7f : 0f));
        }

        private Vector3 BehindIt(Vector3 where, int half) => OnItsSide(new Vector3(where.x, 0f, where.z + half * Behind), half);

        /// <summary>Where it can get the ball with the least skating. Often that is where it stands.</summary>
        private Vector3 NearIt(Vector3 at, int half)
        {
            var from = Vector3.ProjectOnPlane(at - comesDown, Vector3.up);
            return OnItsSide(comesDown + from.normalized * Mathf.Clamp(from.magnitude, Behind - Off, Behind + Off), half);
        }

        private Vector3 OnItsSide(Vector3 where, int half)
        {
            var court = mode.Field;
            return new Vector3(Mathf.Clamp(where.x, -court.HalfWidth + 0.8f, court.HalfWidth - 0.8f), 0f, half * Mathf.Clamp(where.z * half, 1.2f, court.HalfLength - 0.8f));
        }

        /// <summary>
        /// A stick that only seems to hit the ball must not push it around either. That is so for as long as there is
        /// this stick: everybody gets a new one when the mode changes.
        /// </summary>
        private static void Leave(Stick stick)
        {
            foreach (var part in stick.GetComponentsInChildren<Collider>(true))
            {
                part.excludeLayers |= LayerMask.GetMask("Puck");
                part.layerOverridePriority = 2;     // the ball has 1, see BallBody
            }
        }

        private static void Go(BotInputDriver driver, PlayerBody body, Vector3 goal, bool hurry, Vector3 lookAt)
        {
            var way = Vector3.ProjectOnPlane(Arena.ToWorld(goal) - body.transform.position, Vector3.up);
            var velocity = Vector3.ProjectOnPlane(body.Rigidbody.linearVelocity, Vector3.up);
            if (way.magnitude < Mathf.Max(0.5f, Glide(velocity)))
            {
                driver.HoldFacing(lookAt);
                Brake(driver.Player, body);
            }
            else Skate(driver, body, way, hurry && way.magnitude > 1.5f);
        }

        /// <summary>Through the ball, so that it really gets there, or low and ready in front of it.</summary>
        private static void HoldStick(Player me, PlayerBody body, Puck ball)
        {
            var input = me.PlayerInput;
            float pitch = 45f, yaw = 0f;
            if (ball && me.StickPositioner)
            {
                var way = ball.transform.position - me.StickPositioner.RaycastOriginPosition;
                float along = new Vector2(way.x, way.z).magnitude;
                yaw = Vector3.SignedAngle(body.transform.forward, new Vector3(way.x, 0f, way.z), Vector3.up);
                if (along < 6f) pitch = Mathf.Atan2(-way.y, along) * Mathf.Rad2Deg;
            }
            input.StickRaycastOriginAngleInput.ServerValue = VectorMath.Vector2Clamp(new Vector2(pitch, yaw), input.MinimumStickRaycastOriginAngle, input.MaximumStickRaycastOriginAngle);
            input.LookAngleInput.ServerValue = new Vector2(Mathf.Clamp(pitch - 20f, -25f, 25f), Mathf.Clamp(yaw, -90f, 90f));
        }

        /// <summary>Whether it can get the ball from where it stands, and whether it has to, or its stick is there.</summary>
        private static bool AtBall(Player me, Puck ball, out bool now)
        {
            now = false;
            var middle = me.PlayerBody.transform.position;
            var where = ball.transform.position;
            if (Vector3.ProjectOnPlane(where - middle, Vector3.up).magnitude > Reach) return false;
            now = where.y < LastChance || me.Stick && ToLine(where, me.StickPositioner.RaycastOriginPosition, me.Stick.BladeHandlePosition) < AtStick;
            return true;
        }

        private static float ToLine(Vector3 point, Vector3 from, Vector3 to)
        {
            var line = to - from;
            return (from + line * Mathf.Clamp01(Vector3.Dot(point - from, line) / line.sqrMagnitude) - point).magnitude;
        }

        private void Play(Player me, Puck ball, int half, bool serve)
        {
            var court = mode.Field;
            var from = Arena.ToCourt(ball.Rigidbody.position);
            int left = court.Touches - mode.TouchesOf(me.Team);
            var mate = PlayerRegistry.GetPlayersByTeam(me.Team).Where(p => p != me && p.PlayerBody).OrderBy(p => Arena.ToCourt(p.PlayerBody.transform.position).z * half).FirstOrDefault();
            Vector3 speed;
            if (serve || left <= 1 || !mate || Random.value < 0.2f)
            {
                // Anywhere, or not too far from one of the others, so that there is more to play.
                var to = new Vector3(Random.Range(-0.8f, 0.8f) * court.HalfWidth, court.Lying, -half * Random.Range(0.25f, 0.85f) * court.HalfLength);
                var others = PlayerRegistry.GetPlayers().Where(p => p.PlayerBody && PlayerUtils.IsPlayingTeam(p.Team) && p.Team != me.Team).ToList();
                if (others.Count > 0 && Random.value < 0.6f) to = Vector3.MoveTowards(to, Arena.ToCourt(others[Random.Range(0, others.Count)].PlayerBody.transform.position), 5f);
                to.y = court.Lying;
                speed = BallPath.Over(court, from, to, court.OverNet + Random.Range(0.3f, 2f));
            }
            else
            {
                // High, and a little in front of them, so that they have the time to get there.
                var to = Arena.ToCourt(mate.PlayerBody.transform.position);
                to = new Vector3(to.x, HitsAt, half * Mathf.Max(1.8f, to.z * half - Behind));
                speed = BallPath.Throw(court, from, to, Mathf.Max(from.y, court.OverNet) + Random.Range(0.8f, 2f));
            }
            if (!serve && Random.value < GoesWrong) speed = new Vector3(speed.x + Random.Range(-3f, 3f), speed.y * Random.Range(0.6f, 1f), speed.z + Random.Range(-3f, 3f));
            mode.Hit(me, Arena.WayInWorld(speed));
        }
    }
}
