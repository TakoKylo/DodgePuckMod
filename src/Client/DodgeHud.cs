using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static Dodgeball.HudKit;

namespace Dodgeball
{
    /// <summary>
    /// Dodgeball's part of the screen: who is still standing (a dot per player under the scoreboard), in sudden death
    /// when the next zone closes in (under that), who put whom out and how, and on the card the round news and what
    /// being out means for you.
    /// </summary>
    internal static class DodgeHud
    {
        private const float OutSeconds = 3f;
        private const float WarningDistance = 1.5f, WarningInCircle = 0.8f;
        private const int HurryAt = 5;              // seconds before the next zone
        private const string Rules = "Hit them with a ball. Stay between the centre line and your back line.";

        private static VisualElement blueDots, redDots, dots, countdown, countdownGlass;
        private static Label seconds;
        private static string dotsShown;
        private static int secondsShown;

        // How you went out yourself.
        private static string howOut;
        private static float outUntil;

        public static void Tick(bool on)
        {
            if (!on)
            {
                Show(dots, false);
                Show(countdown, false);
                return;
            }
            ShowDots();
            ShowCountdown();
            ShowCard();
        }

        public static void Forget() => outUntil = 0f;

        public static void Introduce() => Hud.Tell("DODGEBALL", Rules, Color.white, ToastTone.Info, 6f);

        // ---- news ----

        public static void Report(GameEvent happening)
        {
            if (!Hud.IsUp) return;
            var subject = Find(happening.Subject);
            var other = Find(happening.Other);
            string how = Words.How(happening), via = happening.Off == Bounce.Player ? " " + NameOf(Find(happening.Via)) : "";
            switch (happening.What)
            {
                case Happening.Hit:
                    Hud.AddLine(ToneFor(subject), NameOf(other), NameOf(subject), how.ToUpper() + via);
                    Mine(subject, $"{Capital(how)}{via} by {NameOf(other)}");
                    break;
                case Happening.TippedIn:
                    Hud.AddLine(ToneFor(subject), NameOf(other), NameOf(subject), how.ToUpper());
                    Mine(subject, NameOf(other) + " tipped your shot into their own net");
                    break;
                case Happening.CrossedCentre:
                case Happening.CrossedBackLine:
                case Happening.CrossedSideLine:
                case Happening.LeftCircle:
                case Happening.CaughtByZone:
                    Hud.AddLine(ToneFor(subject), NameOf(subject), null, how.ToUpper());
                    Mine(subject, Capital(how));
                    break;
                case Happening.Revived:
                    Hud.AddLine(ToastTone.Success, NameOf(subject), null, other ? "BACK IN, GOAL BY " + NameOf(other) : "BACK IN");
                    if (!subject || subject != PlayerRegistry.LocalPlayer) break;
                    outUntil = 0f;
                    Hud.Tell("YOU'RE BACK IN", "Nobody can put you out for a moment.", Color.white, ToastTone.Success);
                    break;
                case Happening.RoundWon:
                    Hud.Tell(happening.Team == PlayerTeam.Blue ? "BLUE WINS THE ROUND" : "RED WINS THE ROUND", null, Ink(happening.Team), ToastTone.Success);
                    break;
                case Happening.RoundDrawn:
                    Hud.Tell("ROUND DRAWN", "Nobody gets the point.", Color.white, ToastTone.Info);
                    break;
                case Happening.SuddenDeath:
                    Hud.Tell("SUDDEN DEATH", "No more revivals. The back lines close in to the dotted lines.", Warning, ToastTone.Warning);
                    break;
                case Happening.SidesClosing:
                    Hud.Tell("IT ALL CLOSES IN", "Get to the centre circle.", Warning, ToastTone.Warning);
                    break;
            }
        }

        private static void Mine(Player subject, string how)
        {
            if (!subject || subject != PlayerRegistry.LocalPlayer) return;
            howOut = how + ".";
            outUntil = Time.unscaledTime + OutSeconds;
        }

        /// <summary>Bad news is only bad for one team.</summary>
        private static ToastTone ToneFor(Player loser)
        {
            var me = PlayerRegistry.LocalPlayer;
            if (!me || !loser || !PlayerUtils.IsPlayingTeam(me.Team)) return ToastTone.Info;
            return loser == me ? ToastTone.Error : loser.Team == me.Team ? ToastTone.Warning : ToastTone.Success;
        }

        // ---- who is standing ----

        private static void ShowDots()
        {
            bool playing = GameplayUtils.IsGameInProgress(GlobalStateManager.GameState.Phase);
            Show(dots, playing);
            if (!playing) return;
            var blue = Standing(PlayerTeam.Blue);
            var red = Standing(PlayerTeam.Red);
            string now = $"{blue.standing}/{blue.all} {red.standing}/{red.all}";
            if (now == dotsShown) return;
            dotsShown = now;
            float wide = Mathf.Max(1, blue.all, red.all) * (DotSize + 2f * DotGap);
            // The first to go are the dots furthest from the middle.
            Fill(blueDots, PlayerTeam.Blue, blue.standing, blue.all, wide);
            Fill(redDots, PlayerTeam.Red, red.standing, red.all, wide);
        }

        private static (int standing, int all) Standing(PlayerTeam team)
        {
            int standing = 0, all = 0;
            foreach (var player in PlayerRegistry.GetPlayersByTeam(team))
            {
                bool isOut = Wire.State.Out.Contains(player.NetworkObjectId);
                if (!isOut && !(player.Phase == PlayerPhase.Play && player.IsCharacterSpawned)) continue;   // choosing a position
                all++;
                if (!isOut) standing++;
            }
            return (standing, all);
        }

        // ---- the next zone ----

        private static void ShowCountdown()
        {
            int left = ClockWords.UntilNextZone;
            Show(countdown, left > 0);
            if (left == 0 || left == secondsShown) return;
            secondsShown = left;
            seconds.text = $"{left / 60}:{left % 60:00}";
            Glass.SetTone(countdownGlass, left <= HurryAt ? ToastTone.Error : ToastTone.Warning);
        }

        // ---- what it means for you ----

        private static void ShowCard()
        {
            var me = PlayerRegistry.LocalPlayer;
            var game = GlobalStateManager.GameState;
            bool plays = me && PlayerUtils.IsPlayingTeam(me.Team), round = plays && game.Phase == GamePhase.Play;
            int place = round ? Teammates(me.Team).IndexOf(me.NetworkObjectId) : -1;
            // A line you are about to cross can't wait for the news.
            string line = round && place < 0 && me.PlayerBody ? LineAhead(me) : null;

            if (place >= 0 && Time.unscaledTime < outUntil) Hud.Fill("YOU'RE OUT", Color.white, ToastTone.Error, howOut);
            else if (line != null) Hud.Fill(line, Warning, ToastTone.Warning, "Cross it and you're out.");
            else if (Hud.TellNews($"{game.BlueScore} - {game.RedScore}")) return;
            else if (place >= 0)
            {
                var watched = TeamCamera.Watching;
                Hud.Fill(watched ? "WATCHING " + Inked(PlayerUtils.GetDisplayName(watched).ToUpper(), watched.Team) : "YOU'RE OUT", Color.white, ToastTone.Error,
                    game.IsOvertime ? "You're back next round."
                        : place == 0 ? "You're next. One goal by your team brings you back."
                        : $"You're {Ordinal(place + 1)} in line. Every goal by your team brings one player back.",
                    TeamCamera.Choices > 1 ? "LEFT CLICK: NEXT PLAYER    RIGHT CLICK: PREVIOUS" : null);
            }
            else if (plays && game.Phase == GamePhase.FaceOff && game.Period <= 1) Hud.Fill("DODGEBALL", Color.white, ToastTone.Info, Rules);
            else Hud.NoCard();
        }

        /// <summary>The line you are close to crossing, if there is one.</summary>
        private static string LineAhead(Player me)
        {
            var at = Arena.ToCourt(me.PlayerBody.transform.position);
            var area = CourtView.AreaNow;
            float near = area.IsCircle ? WarningInCircle : WarningDistance;
            if (at.z * Court.Side(me.Team) < near) return "CENTRE LINE";
            var way = area.Outwards(at);
            bool wall = area.Side >= Court.HalfWidth && way.z == 0f;
            if (wall || area.Outside(at) < -near) return null;
            return area.IsCircle ? "EDGE OF THE CIRCLE" : Mathf.Abs(way.z) >= Mathf.Abs(way.x) ? "BACK LINE" : "SIDE LINE";
        }

        private static List<ulong> Teammates(PlayerTeam team) => Wire.State.Out.Where(id => Find(id) is Player player && player && player.Team == team).ToList();

        // ---- building it ----

        public static void Build(VisualElement root)
        {
            dots = TeamDots(root, out blueDots, out redDots);
            dotsShown = null;

            countdown = Centred(root);
            countdown.style.top = 148;
            countdownGlass = Glass.Panel(out var outer, 4, 10);
            countdownGlass.style.flexDirection = FlexDirection.Row;
            countdownGlass.style.alignItems = Align.Center;
            Text(countdownGlass, NameSize).text = "NEXT ZONE CLOSES IN";
            seconds = Text(countdownGlass, TitleSize);
            seconds.style.color = Warning;
            seconds.style.marginLeft = 8;
            seconds.style.minWidth = 32;        // so that the rest stays where it is
            countdown.Add(outer);
            secondsShown = 0;
        }
    }
}
