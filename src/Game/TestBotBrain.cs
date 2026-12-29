using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// A bot to test against. It keeps to its own court, also while that closes in, fetches balls and
    /// throws them at whoever is standing, or at the goal when a teammate is out. The throw itself is
    /// made up: the ball just leaves its stick, because the game's bots can't aim a shot.
    /// </summary>
    internal sealed class TestBotBrain : BotBrain
    {
        private const float Reach = 2.4f;
        private const float KeepOff = 2f;       // how close to a line it wants to be
        private const float Braking = 3.5f;     // m/s²
        private const float LookEvery = 0.4f;
        private const float Hardest = 29f;      // m/s, the game allows 30

        private readonly DodgeballGameMode mode;
        private readonly bool plays;
        private readonly float seed = Random.value * 100f;
        private float nextThrow = Time.time + Random.Range(1f, 3f);
        private float nextLook;
        private Puck ball;

        public TestBotBrain(DodgeballGameMode mode, bool plays)
        {
            this.mode = mode;
            this.plays = plays;
        }

        public override void Tick(in BotContext context, BotInputDriver driver)
        {
            var me = driver.Player;
            var body = me.PlayerBody;
            if (!body || !mode.IsInitialized) return;
            var at = body.transform.position;
            int side = Court.Side(me.Team);
            var enemy = Vector3.back * (side * 15f);
            if (!plays || mode.IsOut(me))
            {
                driver.HoldFacing(at + body.transform.forward);
                Brake(me, body);
                return;
            }

            if (Time.time >= nextLook)
            {
                nextLook = Time.time + LookEvery;
                ball = FindBall(me, at, side);
            }
            var toBall = ball ? ball.transform.position - at : Vector3.zero;
            toBall.y = 0f;
            if (ball && toBall.magnitude < Reach && Time.time >= nextThrow && ball.Rigidbody.linearVelocity.magnitude < 6f)
            {
                nextThrow = Time.time + Random.Range(2.5f, 5f);
                Shoot(me, side);
                return;
            }

            // Behind the ball, or wandering about when there is none.
            var goal = ball ? ball.transform.position + Vector3.forward * (side * 1.2f)
                : Arena.OnFloor(Arena.ToCourt(context.HomePosition).x + Mathf.Sin(Time.time * 0.5f + seed) * 5f, side * (mode.AreaNow.Back * 0.5f + Mathf.Sin(Time.time * 0.37f + seed) * 4f));
            goal = Inside(goal, side);
            // Too close to a line, or passed by one that is closing in: that comes first.
            var safe = Inside(at, side);
            if ((at - safe).magnitude > 0.4f) goal = safe;
            var velocity = Vector3.ProjectOnPlane(body.Rigidbody.linearVelocity, Vector3.up);
            float glide = velocity.sqrMagnitude / (2f * Braking);   // how far it goes on from here with the brakes on
            var stop = at + velocity.normalized * glide;
            var toGoal = Vector3.ProjectOnPlane(goal - at, Vector3.up);
            bool leaving = (stop - Inside(stop, side)).sqrMagnitude > (at - Inside(at, side)).sqrMagnitude + 0.01f;
            if (leaving || toGoal.magnitude < Mathf.Max(0.8f, glide))
            {
                driver.HoldFacing(ball && toBall.magnitude > 0.5f ? ball.transform.position : enemy);
                Brake(me, body);
            }
            else Skate(driver, body, toGoal);
            driver.AimStickAt(ball, ball ? toBall : enemy - at, ball ? toBall.magnitude : 99f);
        }

        private static void Brake(Player me, PlayerBody body) =>
            me.PlayerInput.StopInput.ServerValue = Vector3.ProjectOnPlane(body.Rigidbody.linearVelocity, Vector3.up).sqrMagnitude > 0.04f;

        /// <summary>Forwards, or backwards when it is behind: a turn on the way would take it over a line.</summary>
        private static void Skate(BotInputDriver driver, PlayerBody body, Vector3 way)
        {
            float ahead = Vector3.Angle(body.transform.forward, way);
            if (ahead < 60f) driver.MoveToward(body.transform.position + way, false);
            else if (ahead < 120f) driver.HoldFacing(body.transform.position + way);
            else
            {
                var input = driver.Player.PlayerInput;
                float turn = Vector3.SignedAngle(body.transform.forward, -way, Vector3.up);
                input.MoveInput.ServerValue = new Vector2(Mathf.Clamp(turn / 45f, -1f, 1f), -1f);
                input.SprintInput.ServerValue = false;
                input.StopInput.ServerValue = false;
            }
        }

        /// <summary>The nearest point that is safely within the lines.</summary>
        private Vector3 Inside(Vector3 point, int side)
        {
            var inside = mode.AreaNow.Inset(KeepOff).Nearest(Arena.ToCourt(point));
            return Arena.OnFloor(inside.x, side * Mathf.Max(inside.z * side, KeepOff - 0.4f));
        }

        /// <summary>The nearest ball on its side that no teammate is closer to.</summary>
        private Puck FindBall(Player me, Vector3 at, int side)
        {
            var mates = PlayerRegistry.GetPlayersByTeam(me.Team).Where(p => p != me && p.IsBot && p.PlayerBody && !mode.IsOut(p)).ToList();
            return PuckRegistry.GetPucks()
                .Where(p => p && !p.IsReplay && Arena.ToCourt(p.transform.position).z * side > -0.8f)
                .Where(p => (p.transform.position - Inside(p.transform.position, side)).magnitude < Reach)
                .OrderBy(p => (p.transform.position - at).sqrMagnitude)
                .FirstOrDefault(p => mates.All(m => (m.PlayerBody.transform.position - p.transform.position).sqrMagnitude >= (at - p.transform.position).sqrMagnitude));
        }

        private void Shoot(Player me, int side)
        {
            var from = ball.transform.position;
            var targets = PlayerRegistry.GetPlayers().Where(p => p.Team != me.Team && PlayerUtils.IsPlayingTeam(p.Team) && p.PlayerBody && !mode.IsOut(p)).ToList();
            bool atGoal = !mode.InSuddenDeath && mode.WaitingFor(me.Team).Any() && Random.value < 0.35f;
            if (targets.Count == 0 && !atGoal) return;

            Vector3 shot;
            if (atGoal)
            {
                // Low: it may bounce on its way there.
                var way = Arena.OnFloor(0f, -side * 40.3f) + Vector3.right * Random.Range(-1.3f, 1.3f) - from;
                shot = Vector3.ProjectOnPlane(way, Vector3.up).normalized * 28f + Vector3.up * 4.5f;
            }
            else
            {
                var victim = targets.OrderBy(p => Vector3.Distance(from, p.PlayerBody.transform.position) + Random.value * 12f).First().PlayerBody;
                var target = victim.transform.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.9f, 0f);
                float time = Vector3.Distance(from, target) / Random.Range(17f, 24f);
                shot = Vector3.ClampMagnitude(Arc(ball, target + victim.Rigidbody.linearVelocity * time - from, time), Hardest);
            }
            Flight.Throw(ball, me, shot);
        }

        /// <summary>How to throw the ball to have it that far away after this time, without a bounce on the way.</summary>
        internal static Vector3 Arc(Puck ball, Vector3 way, float time)
        {
            // The air slows it down, so it gets as far as it would in this time without.
            float drag = Mathf.Max(ball.Rigidbody.linearDamping, 0.001f);
            float worth = (1f - Mathf.Exp(-drag * time)) / drag;
            return (way - Physics.gravity * ((time - worth) / drag)) / worth;
        }
    }
}
