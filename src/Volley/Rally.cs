using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>A rally, from the serve to the point: what sticks do to the ball, and what counts.</summary>
    public sealed partial class VolleyballGameMode
    {
        // From this fast on, in m/s towards the net, somebody who hits a high ball means to smash it.
        private const float Smash = 5f;

        // Nor does a low ball go much higher than it has to, in metres. It would be up there for ages.
        private const float Higher = 2.5f;

        // A stick under a ball that is already higher than the net sends it up at least this far, held and swung.
        private const float HeldPopUp = 0.5f, PopUp = 1f;

        // How fast a stick is where it has the ball, in m/s and apart from its player's own way: up to the first it is only
        // held there (it gives way under the ball), from the second on it is swung.
        private const float Held = 3f, Swung = 8f;

        // Whoever serves can tap the ball up first and then hit it. A stick that is swung less than this, from 0 to 1, taps it.
        // Anything harder is the serve, and there is only one.
        private const int ServeHits = 2;
        private const float Tap = 0.4f;

        // A ball that is tapped up goes at least as high as with a stick that is swung this much, and not faster along the
        // floor than this, in m/s: it stays close.
        private const float Toss = 0.6f, TossSpeed = 2.5f;

        // For this many seconds a ball that is served can't be pressed onto the floor by whoever is on top of it.
        private const double GetsAway = 0.25;

        // It has the whole half to go, so of a stick that is swung a serve gets all of the push, and goes this much higher
        // than a pass, in metres. Of one that is only held there it gets little, and stays close.
        private const float HeldPower = 0.35f, ServeHigher = 0.5f;

        // Sticks hit a ball overhead level, and it falls too much on the way from the back of the court for that to be a
        // serve. So one that is hit forwards rises this fast at first, in m/s, and less the harder it is hit: at the
        // first of these speeds along the floor, and at the second.
        private const float Rises = 3.7f, RisesHard = 2f, Slow = 12f, Hard = 20f;

        // ---- the serve ----

        private void PrepareServe(bool again = false)
        {
            var same = again ? server : null;
            ForgetRally();
            EventManager.Trigger<PucksDespawnRequested>();
            server = same ? same : NextServer();
            waits = true;
            Place(() => spot = PlaceToServe(), puck => ball = puck);
        }

        /// <summary>Whoever of the team hasn't served for the longest.</summary>
        private Player NextServer() => PlayerRegistry.GetPlayersByTeam(serves).Where(p => p && CanPlayerEnterPhase(p, PlayerPhase.Play))
            .OrderBy(p => served.TryGetValue(p, out int when) ? when : 0).ThenBy(p => p.NetworkObjectId).FirstOrDefault();

        /// <summary>At the back of the court, in front of whoever serves, but not where somebody else stands.</summary>
        private Vector3 PlaceToServe()
        {
            var at = Vector3.zero;
            if (server && server.PlayerBody) at = Arena.ToCourt(server.PlayerBody.transform.position);
            else if (server && server.PlayerPosition) at = Arena.ToCourt(server.PlayerPosition.transform.position);
            float wide = court.HalfWidth - 1.5f, z = (court.HalfLength - ServeFromWall) * Court.Side(serves);
            Vector3 There(float x) => Arena.ToWorld(new Vector3(x, court.Lying + ServeHeight, z));
            at.x = Mathf.Clamp(at.x, -wide, wide);
            for (float off = 0f; off < wide; off += 0.5f)
                foreach (float x in new[] { at.x - off, at.x + off })
                    if (Mathf.Abs(x) <= wide && !Physics.CheckSphere(There(x), court.BallRadius + 0.3f, LayerMask.GetMask("Player", "Player Mesh"), QueryTriggerInteraction.Ignore)) return There(x);
            return There(at.x);
        }

        private void Served(Player by)
        {
            waits = false;
            served[by] = GameManager.Period;
            servedAt = Time.timeAsDouble;
            onSide = Court.Side(serves);
            // There is no clock in a rally. Point starts it again.
            StopClock();
            GameManager.Server_SetGameState(null, 0);
            Count(by);
            course.Serve = true;
            serveHits = 1;
            tapped = true;
            Log.Info($"{by.Username} serves");
        }

        /// <summary>It has been waiting for too long.</summary>
        private void TooLate()
        {
            if (!(PlayerUtils.GetOpposingTeam(serves) is PlayerTeam others)) return;
            if (server) served[server] = GameManager.Period;
            last = server;
            waits = false;
            servedAt = Time.timeAsDouble;
            Point(others, VolleyNews.Late);
        }

        /// <summary>The same serve once more: the ball got stuck, or somebody wants it so.</summary>
        private void Again()
        {
            StartClock();
            GameManager.Server_SetGameState(null, Config.phaseDurationMap[GamePhase.Play]);
            Announce(new VolleyEvent { What = VolleyNews.Again }, "That one doesn't count. The same serve again.");
            PrepareServe(true);
        }

        // ---- touches ----

        private bool Counts(VolleyBall which) => which.Puck == ball && GameManager.Phase == GamePhase.Play;

        /// <summary>It waits for the serve, or has been hit for that a moment ago.</summary>
        internal bool GetsServed(VolleyBall which) => Counts(which) && (waits || course.Serve && serveHits == 1 && Time.timeAsDouble - servedAt < GetsAway);

        private bool CanHitAgain => tapped && serveHits < ServeHits;

        /// <summary>Whether this player's stick can do anything to the ball where that is now.</summary>
        internal bool Reaches(VolleyBall which, Player player)
        {
            var at = which.Path.At;
            // Sticks go through the net, so they get to the ball on the other side of it.
            if (at.z * Court.Side(player.Team) < 0f && at.y < court.OverNet) return false;
            if (!Counts(which)) return true;
            if (waits) return player.Team == serves;
            // A serve is over the net before anybody else of the team that serves can have it.
            if (!course.Serve || player.Team != course.By) return true;
            return player == last && (which.IsOn(player) || CanHitAgain && at.z * Court.Side(player.Team) > 0f);
        }

        /// <summary>A stick has the ball, and pushes it that way. False if the rally is over with that.</summary>
        /// <param name="swing">How fast the stick is there.</param>
        /// <param name="isNew">It didn't have the ball a moment ago.</param>
        internal bool Struck(VolleyBall which, Player player, Vector3 push, Vector3 swing, bool isNew)
        {
            var path = which.Path;
            int half = path.At.z > 0f ? 1 : -1;
            bool counts = Counts(which);
            if (counts && waits) Served(player);
            else if (counts && isNew && !(course.Serve && player.Team == course.By ? ServedAgain() : Count(player, path.At))) return false;
            bool serve = counts && course.Serve;
            if (player.PlayerBody) swing -= Arena.WayOnCourt(player.PlayerBody.Rigidbody.linearVelocity);
            float swung = Mathf.InverseLerp(Held, Swung, swing.magnitude);
            // The ball that waits is so low that most sticks get to it from above. It goes up all the same.
            float power = serve ? Mathf.Lerp(HeldPower, 1f, swung) : Config.passPower, lift = Config.lift + (serve ? ServeHigher : 0f);
            if (serve && serveHits == 1)
            {
                // The hardest that a swing has it is what counts.
                tapped &= swung < Tap;
                (swung, push.y) = (Mathf.Max(swung, Toss), 1f);
            }
            else if (serve && !which.Low && push.y > -0.5f) path.Speed.y = Mathf.Max(path.Speed.y, swung * Mathf.Lerp(Rises, RisesHard, Mathf.InverseLerp(Slow, Hard, new Vector2(path.Speed.x, path.Speed.z).magnitude)));
            path.Speed = Sent(path.At, path.Speed, push, half, which.Low, power, Mathf.Lerp(Config.heldLift, lift, swung), swung, !serve ? Config.passSpeed : tapped && serveHits == 1 ? TossSpeed : Config.serveSpeed);
            which.Path = path;
            return true;
        }

        /// <summary>Whoever serves has tapped the ball up, and hits it now. What it has met until then doesn't matter.</summary>
        private bool ServedAgain()
        {
            serveHits++;
            course = new Course { By = course.By, Serve = true };
            stateDirty = true;
            return true;
        }

        /// <summary>The ball in play comes off somebody. That is no touch, but it isn't the others' ball any longer.</summary>
        internal void OffBody(VolleyBall which, Player player)
        {
            if (!Counts(which) || waits || player.Team == course.By || !PlayerUtils.IsPlayingTeam(player.Team)) return;
            course = new Course { By = player.Team };
            stateDirty = true;
        }

        internal void OffWall(VolleyBall which, Wall wall)
        {
            if (!Counts(which) || waits) return;
            stateDirty = true;
            if (course.Meets(court, wall, which.Path.At.z, out var how)) Out(how);
        }

        private void Out(VolleyNews how)
        {
            if (PlayerUtils.GetOpposingTeam(course.By) is PlayerTeam others) Point(others, how);
        }

        /// <summary>A made-up touch, for bots and tests: the ball leaves this player's stick with that speed.</summary>
        internal void Hit(Player player, Vector3 speed)
        {
            if (!InPlay || !ball.TryGetComponent<VolleyBall>(out var it) || waits && player.Team != serves || course.Serve && player.Team == course.By && (player != last || !CanHitAgain)) return;
            bool isNew = it.Touch(player);
            it.Lose();
            if (waits)
            {
                Served(player);
                tapped = new Vector2(speed.x, speed.z).magnitude <= TossSpeed;
            }
            else if (isNew && !(course.Serve && player.Team == course.By ? ServedAgain() : Count(player, it.Path.At))) return;
            ball.Rigidbody.linearVelocity = Vector3.ClampMagnitude(speed, Config.smashSpeed);
        }

        /// <summary>One more touch, of a ball that is there. False if that ends the rally.</summary>
        private bool Count(Player player, Vector3 at)
        {
            // No block, no set and no smash: a serve has to come down to the net's height first.
            if (course.Serve && player.Team != course.By && at.y > court.OverNet)
            {
                (last, before) = (player, null);
                Point(course.By, VolleyNews.ServeTouched);
                return false;
            }
            Count(player);
            if (touches <= court.Touches) return true;
            if (PlayerUtils.GetOpposingTeam(player.Team) is PlayerTeam others) Point(others, VolleyNews.TooMany);
            return false;
        }

        private void Count(Player player)
        {
            // After two walls it takes somebody else to get it over the net, if there is anybody.
            bool again = player == last && player.Team == course.By && course.Walls > 1 && PlayerRegistry.GetPlayersByTeam(player.Team).Any(p => p != player && p.PlayerBody);
            course = new Course { By = player.Team, Walls = again ? course.Walls : (byte)0 };
            if (player.Team != side)
            {
                side = player.Team;
                touches = 0;
            }
            touches++;
            rally++;
            if (player != last)
            {
                before = last && last.Team == player.Team ? last : null;
                last = player;
            }
            stateDirty = true;
        }

        /// <summary>
        /// What becomes of a ball that a stick sends off like this. The game's sticks are made for pucks: they hardly
        /// lift a ball, and mostly far too hard. So one from below the net's top goes up in an arc, not faster along the
        /// floor than somebody can follow. One from above it goes the way it is hit, and that can be a smash.
        /// </summary>
        /// <param name="half">Which side of the net it is on, 1 for blue's.</param>
        /// <param name="low">It is hit from below the net's top.</param>
        /// <param name="power">How much of the push along the floor one from below the net's top gets.</param>
        /// <param name="lift">How far above the net that goes up, in metres.</param>
        /// <param name="swung">From 0 for a stick that is only held there to 1 for one that is swung.</param>
        /// <param name="fastest">How fast one from below the net's top may go along the floor.</param>
        private Vector3 Sent(Vector3 at, Vector3 speed, Vector3 push, int half, bool low, float power, float lift, float swung, float fastest)
        {
            bool up = low || push.y > 0.5f;
            if (low && Config.lift > 0f)
            {
                // Hit on its top it goes down, and that is that.
                if (push.y < -0.5f) return speed;
                float high = Mathf.Max(0.3f, court.OverNet + lift - at.y);
                var along = Vector3.ClampMagnitude(new Vector3(speed.x, 0f, speed.z) * power, fastest);
                speed = new Vector3(along.x, Mathf.Clamp(speed.y, BallPath.Up(court, high), BallPath.Up(court, high + Higher)), along.z);
            }
            else if (up) speed.y = Mathf.Max(speed.y, BallPath.Up(court, Mathf.Lerp(HeldPopUp, PopUp, swung)));
            return Vector3.ClampMagnitude(OverNet(at, speed, half, up), Config.smashSpeed);
        }

        /// <summary>Has a ball that would only just not get over the net do so. All others go the way they are hit.</summary>
        private Vector3 OverNet(Vector3 at, Vector3 speed, int half, bool up)
        {
            float way = at.z * half, towards = -speed.z * half;
            if (way <= 0f || towards < (up ? 1f : Smash)) return speed;
            float seconds = BallPath.Seconds(court, way / towards), high = at.y + speed.y * seconds - court.Fall * seconds * seconds / 2f;
            float misses = court.OverNet + BallPath.Spare - high;
            if (misses > 0f && misses <= Config.netHelp + BallPath.Spare) speed.y += misses / seconds;
            return speed;
        }

        // ---- the point ----

        /// <summary>A ball comes down on the floor.</summary>
        internal void Landed(VolleyBall which)
        {
            if (which.Puck != ball || waits || GameManager.Phase != GamePhase.Play) return;
            var winner = which.Path.At.z > 0f ? PlayerTeam.Red : PlayerTeam.Blue;
            Point(winner, !last || last.Team != winner ? VolleyNews.Dropped : rally == 1 ? VolleyNews.Ace : VolleyNews.Winner);
        }

        private void Point(PlayerTeam winner, VolleyNews how)
        {
            if (GameManager.Phase != GamePhase.Play) return;
            Log.Info($"rally {GameManager.Period}: {how}, {rally} touches in {Time.timeAsDouble - servedAt:F1} s");
            var news = new VolleyEvent { What = how, Team = winner, Subject = Id(last), Other = Id(before), Where = ball ? ball.transform.position : Vector3.zero };
            string by = last ? PlayerUtils.GetColoredUsername(last) : "somebody", chat;
            // It can be somebody else's fault: off whom it went out had no touch.
            string its = last && last.Team != winner ? $", last touched by {by}" : "";
            if (its == "" && how >= VolleyNews.Ceiling && how <= VolleyNews.TwoWalls) news.Subject = 0;
            switch (how)
            {
                case VolleyNews.Ace: chat = $"Ace by {by}!"; break;
                case VolleyNews.Winner: chat = $"Point by {by}" + (before ? $", set up by {PlayerUtils.GetColoredUsername(before)}" : ""); break;
                case VolleyNews.TooMany: chat = $"{Words.Number(court.Touches + 1)} touches, the last by {by}"; break;
                case VolleyNews.Ceiling: chat = "Out at the ceiling" + its; break;
                case VolleyNews.BackWall: chat = "Out at the back wall" + its; break;
                case VolleyNews.TwoWalls: chat = "Out at two walls" + its; break;
                case VolleyNews.ServeTouched: chat = $"{by} touched the serve above the net"; break;
                case VolleyNews.Late: chat = $"{by} took too long to serve"; break;
                default: chat = "The ball is down" + (last ? $", last touched by {by}" : ""); break;
            }
            if (how == VolleyNews.Ace || how == VolleyNews.Winner)
            {
                Credit(last, 1);
                Credit(before, 0, 1);
            }

            serves = winner;
            int blue = GameManager.BlueScore + (winner == PlayerTeam.Blue ? 1 : 0), red = GameManager.RedScore + (winner == PlayerTeam.Red ? 1 : 0);
            won = Wins(blue, red) || Wins(red, blue);
            var phase = winner == PlayerTeam.Blue ? GamePhase.BlueScore : GamePhase.RedScore;
            StartClock();
            GameManager.Server_SetGameState(phase, Config.phaseDurationMap[phase], blueScore: blue, redScore: red);
            UpdateGameResult();
            Announce(news, $"{chat}. {TeamName(winner)} scores: {Score(PlayerTeam.Blue)} - {Score(PlayerTeam.Red)}");
        }
    }
}
