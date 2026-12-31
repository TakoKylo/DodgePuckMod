using UnityEngine;
using UnityEngine.UIElements;
using static Dodgeball.HudKit;

namespace Dodgeball
{
    /// <summary>
    /// Volleyball's part of the screen: under the scoreboard how often each team has touched the ball, and next to that
    /// a ball for the team that serves; who made the point and how; and on the card when it is your serve, and the score
    /// after a point.
    /// </summary>
    internal static class VolleyHud
    {
        private const float IntroSeconds = 8f;
        private const int MostDots = 8;     // with more touches than that nobody counts dots

        private static VisualElement touches, blueDots, redDots, blueServe, redServe;
        private static string shown;

        private static VolleyCourt Field => VolleyWire.State.Court;

        public static void Tick(bool on)
        {
            Show(touches, on && GameplayUtils.IsGameInProgress(GlobalStateManager.GameState.Phase));
            if (!on) return;
            ShowTouches();
            ShowCard();
        }

        public static void Forget() => shown = null;

        private static string Rules => $"Keep the ball off your floor. {Words.Number(Field.Touches)} touch{(Field.Touches == 1 ? "" : "es")}, then it has to be over the net.";
        private static string Walls =>
            Field.CeilingIsOut && Field.BackWallIsOut ? "THE CEILING AND THEIR BACK WALL ARE OUT" :
            Field.CeilingIsOut ? "THE CEILING IS OUT, THE WALLS ARE IN PLAY" :
            Field.BackWallIsOut ? "THEIR BACK WALL IS OUT" : "THE WALLS AND THE CEILING ARE IN PLAY";

        public static void Introduce() => Hud.Tell("VOLLEYBALL", Rules, Color.white, ToastTone.Info, IntroSeconds, Walls);

        // ---- news ----

        public static void Report(VolleyEvent happening)
        {
            if (!Hud.IsUp) return;
            var by = Find(happening.Subject);
            var other = Find(happening.Other);
            var tone = ToneFor(happening.Team);
            string why = null;
            switch (happening.What)
            {
                case VolleyNews.Ace:
                    Hud.AddLine(tone, NameOf(by), null, "ACE");
                    break;
                case VolleyNews.Winner:
                    // Who set it up, and who hit it down.
                    if (other) Hud.AddLine(tone, NameOf(other), NameOf(by), "POINT");
                    else Hud.AddLine(tone, NameOf(by), null, "POINT");
                    break;
                case VolleyNews.Dropped:
                    if (by) Hud.AddLine(tone, NameOf(by), null, "DROPPED IT");
                    break;
                case VolleyNews.TooMany:
                    Hud.AddLine(tone, NameOf(by), null, Ordinal(Field.Touches + 1).ToUpper() + " TOUCH");
                    break;
                case VolleyNews.Ceiling: why = Out(tone, by, "HIT THE CEILING", "Out: it hit the ceiling."); break;
                case VolleyNews.BackWall: why = Out(tone, by, "HIT THE BACK WALL", "Out: it hit the back wall."); break;
                case VolleyNews.TwoWalls: why = Out(tone, by, "HIT TWO WALLS", "Out: it hit two walls."); break;
                case VolleyNews.ServeTouched: why = Out(tone, by, "TOUCHED THE SERVE", "A serve has to drop below the net's top first."); break;
                case VolleyNews.Late: why = Out(tone, by, "TOOK TOO LONG", "Nobody served in time."); break;
                case VolleyNews.Again:
                    Hud.Tell("ONCE MORE", "That one doesn't count. The same serve again.", Color.white, ToastTone.Info);
                    return;
            }
            Hud.Tell(happening.Team == PlayerTeam.Blue ? "POINT FOR BLUE" : "POINT FOR RED", why, Ink(happening.Team), tone);
        }

        private static string Out(ToastTone tone, Player by, string how, string why)
        {
            if (by) Hud.AddLine(tone, NameOf(by), null, how);
            return why;
        }

        private static ToastTone ToneFor(PlayerTeam winner)
        {
            var me = PlayerRegistry.LocalPlayer;
            if (!me || !PlayerUtils.IsPlayingTeam(me.Team)) return ToastTone.Info;
            return me.Team == winner ? ToastTone.Success : ToastTone.Warning;
        }

        // ---- touches ----

        private static void ShowTouches()
        {
            var state = VolleyWire.State;
            string now = $"{state.Side} {state.Touches} {state.Serves} {Field.Touches}";
            if (now == shown) return;
            shown = now;
            int all = Field.Touches > MostDots ? 0 : Field.Touches;
            float wide = Mathf.Max(1, all) * (DotSize + 2f * DotGap);
            Fill(blueDots, PlayerTeam.Blue, state.Side == PlayerTeam.Blue ? state.Touches : 0, all, wide);
            Fill(redDots, PlayerTeam.Red, state.Side == PlayerTeam.Red ? state.Touches : 0, all, wide);
            // They keep their place when they aren't there, so that the dots stay where they are.
            blueServe.style.visibility = state.Serves == PlayerTeam.Blue ? Visibility.Visible : Visibility.Hidden;
            redServe.style.visibility = state.Serves == PlayerTeam.Red ? Visibility.Visible : Visibility.Hidden;
        }

        // ---- the card ----

        private static void ShowCard()
        {
            var me = PlayerRegistry.LocalPlayer;
            var game = GlobalStateManager.GameState;
            var state = VolleyWire.State;
            bool plays = me && PlayerUtils.IsPlayingTeam(me.Team);
            string score = $"{game.BlueScore} - {game.RedScore}";
            if (game.Phase == GamePhase.GameOver && game.BlueScore != game.RedScore)
            {
                var winner = game.BlueScore > game.RedScore ? PlayerTeam.Blue : PlayerTeam.Red;
                Hud.Fill(winner == PlayerTeam.Blue ? "BLUE WINS" : "RED WINS", Ink(winner), ToneFor(winner), score);
            }
            else if (plays && game.Phase == GamePhase.Play && state.Serves != PlayerTeam.None && state.Server == me.NetworkObjectId)
                Hud.Fill("YOUR SERVE", Warning, ToastTone.Warning, "The ball is at the back of the court. Swing at it to serve, or tap it up first and hit it then.");
            else if (Hud.TellNews(score)) return;
            else if (plays && game.Phase == GamePhase.FaceOff) Hud.Fill("VOLLEYBALL", Color.white, ToastTone.Info, Rules, Walls);
            else Hud.NoCard();
        }

        // ---- building it ----

        public static void Build(VisualElement root)
        {
            touches = TeamDots(root, out blueDots, out redDots);
            blueServe = Serve(blueDots.parent, 0);
            redServe = Serve(redDots.parent, blueDots.parent.childCount);
            shown = null;
        }

        private static VisualElement Serve(VisualElement row, int at)
        {
            var ball = Dot(DotSize + 2f, Playing.Yellow, true);
            ball.style.marginLeft = ball.style.marginRight = DotGap + 1f;
            row.Insert(at, ball);
            return ball;
        }
    }
}
