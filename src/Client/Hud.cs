using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>
    /// What dodgeball adds to the screen: who is still standing (a dot per player under the scoreboard), in
    /// sudden death when the next zone closes in (under that), who put whom out and how (top right), and a
    /// card with the round news and what being out means for you. All of it is on the glass of the game's
    /// own toasts, and the news about players are toasts.
    /// </summary>
    internal static class Hud
    {
        private const float FeedSeconds = 6f, NewsSeconds = 3f, OutSeconds = 3f;
        private const int FeedLines = 6;
        private const float FeedTop = 170f;         // below the dots
        private const float FeedMargin = 24f, FeedWidth = 380f, FeedHeight = 180f;
        private const float WarningDistance = 1.5f, WarningInCircle = 0.8f;
        private const int FeedSize = 13, HowSize = 11, TitleSize = 15, DetailSize = 12;
        private const int LongestName = 16;
        private const float DotSize = 9f, DotGap = 2f;
        private const int HurryAt = 5;              // seconds before the next zone

        private static readonly Color Warning = new Color(1f, 0.83f, 0.3f);
        private static readonly Color Quiet = new Color(0.85f, 0.86f, 0.88f);

        private static VisualElement root, blueDots, redDots, dots, countdown, countdownGlass, feed, card, cardGlass;
        private static readonly List<Toast> lines = new List<Toast>();
        private static Label title, detail, hint, seconds;
        private static string dotsShown;
        private static int secondsShown;
        private static float feedRight;

        private static string news, newsDetail;
        private static Color newsColor;
        private static ToastTone newsTone;
        private static float newsUntil;

        // How you went out yourself.
        private static string howOut;
        private static float outUntil;

        public static void Tick()
        {
            var screen = Managers.UI ? Managers.UI.RootVisualElement : null;
            if (screen == null || !Glass.Ready) return;
            // The game rebuilds its interface now and then.
            if (root == null || root.parent != screen)
            {
                Remove();
                Build();
                screen.Insert(0, root);     // under the game's own menus
            }
            bool on = Wire.State.Active && GlobalStateManager.UIPhase == UIPhase.Playing && SettingsManager.ShowGameUserInterface;
            Show(root, on);
            if (!on) return;
            ShowDots();
            ShowCountdown();
            ShowCard();
            PlaceFeed();
        }

        public static void Remove()
        {
            foreach (var line in lines) line.Dispose();
            lines.Clear();
            root?.RemoveFromHierarchy();
            root = null;
            dotsShown = null;
            secondsShown = 0;
            newsUntil = outUntil = 0f;
        }

        // ---- news ----

        public static void Report(GameEvent happening)
        {
            if (root == null) return;
            var subject = Find(happening.Subject);
            var other = Find(happening.Other);
            string how = Words.How(happening), via = happening.Off == Bounce.Player ? " " + NameOf(Find(happening.Via)) : "";
            switch (happening.What)
            {
                case Happening.Hit:
                    AddLine(ToneFor(subject), NameOf(other), NameOf(subject), how.ToUpper() + via);
                    Mine(subject, $"{Capital(how)}{via} by {NameOf(other)}");
                    break;
                case Happening.TippedIn:
                    AddLine(ToneFor(subject), NameOf(other), NameOf(subject), how.ToUpper());
                    Mine(subject, NameOf(other) + " tipped your shot into their own net");
                    break;
                case Happening.CrossedCentre:
                case Happening.CrossedBackLine:
                case Happening.CrossedSideLine:
                case Happening.LeftCircle:
                case Happening.CaughtByZone:
                    AddLine(ToneFor(subject), NameOf(subject), null, how.ToUpper());
                    Mine(subject, Capital(how));
                    break;
                case Happening.Revived:
                    AddLine(ToastTone.Success, NameOf(subject), null, other ? "BACK IN, GOAL BY " + NameOf(other) : "BACK IN");
                    if (!subject || subject != PlayerRegistry.LocalPlayer) break;
                    outUntil = 0f;
                    Tell("YOU'RE BACK IN", "Nobody can put you out for a moment.", Color.white, ToastTone.Success);
                    break;
                case Happening.RoundWon:
                    Tell(happening.Team == PlayerTeam.Blue ? "BLUE WINS THE ROUND" : "RED WINS THE ROUND", null, Ink(happening.Team), ToastTone.Success);
                    break;
                case Happening.RoundDrawn:
                    Tell("ROUND DRAWN", "Nobody gets the point.", Color.white, ToastTone.Info);
                    break;
                case Happening.SuddenDeath:
                    Tell("SUDDEN DEATH", "No more revivals. The back lines close in to the dotted lines.", Warning, ToastTone.Warning);
                    break;
                case Happening.SidesClosing:
                    Tell("IT ALL CLOSES IN", "Get to the centre circle.", Warning, ToastTone.Warning);
                    break;
            }
        }

        private static void Mine(Player subject, string how)
        {
            if (!subject || subject != PlayerRegistry.LocalPlayer) return;
            howOut = how + ".";
            outUntil = Time.unscaledTime + OutSeconds;
        }

        private static void Tell(string text, string more, Color color, ToastTone tone)
        {
            news = text;
            newsDetail = more;
            newsColor = color;
            newsTone = tone;
            newsUntil = Time.unscaledTime + NewsSeconds;
        }

        /// <summary>One toast: who did it to whom, with the ball in between, or only who it happened to. Then how, in smaller letters.</summary>
        private static void AddLine(ToastTone tone, string first, string second, string how)
        {
            var toast = Glass.Toast(first, tone, FeedSize, out var panel);
            if (second != null)
            {
                var dot = Dot(DotSize, Look.Rubber, true);
                dot.style.marginLeft = dot.style.marginRight = 7;
                panel.Add(dot);
                panel.Add(Glass.Label(panel, second, FeedSize));
            }
            var words = Glass.Label(panel, how, HowSize);
            words.style.marginLeft = 9;
            words.style.color = Quiet;
            panel.Add(words);

            IgnoreMouse(toast.VisualElement);
            feed.Add(toast.VisualElement);
            lines.Add(toast);
            while (lines.Count > FeedLines) Drop(lines[0]);
            root.schedule.Execute(() => Drop(toast)).StartingIn((long)(FeedSeconds * 1000f));
        }

        private static void Drop(Toast toast)
        {
            if (lines.Remove(toast)) Glass.Exit(toast);
        }

        /// <summary>Bad news is only bad for one team.</summary>
        private static ToastTone ToneFor(Player loser)
        {
            var me = PlayerRegistry.LocalPlayer;
            if (!me || !loser || !PlayerUtils.IsPlayingTeam(me.Team)) return ToastTone.Info;
            return loser == me ? ToastTone.Error : loser.Team == me.Team ? ToastTone.Warning : ToastTone.Success;
        }

        /// <summary>The minimap can be in the same corner. Then the feed goes to the left of it.</summary>
        private static void PlaceFeed()
        {
            float right = FeedMargin, width = root.layout.width;
            if (CourtMap.OnScreen is Rect there)
            {
                var map = root.WorldToLocal(there);
                if (map.xMax > width - FeedMargin - FeedWidth && map.yMin < FeedTop + FeedHeight && map.yMax > FeedTop) right = Mathf.Max(right, width - map.xMin + 12f);
            }
            if (right == feedRight) return;
            feedRight = right;
            feed.style.right = right;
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
            // Both halves as wide as the larger team, so that the gap between them is the middle of the screen.
            float wide = Mathf.Max(1, blue.all, red.all) * (DotSize + 2f * DotGap);
            Fill(blueDots, PlayerTeam.Blue, blue.standing, blue.all, wide, true);
            Fill(redDots, PlayerTeam.Red, red.standing, red.all, wide, false);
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

        /// <summary>The first to go are the dots furthest from the middle.</summary>
        private static void Fill(VisualElement row, PlayerTeam team, int standing, int all, float wide, bool fromTheRight)
        {
            row.Clear();
            row.style.width = wide;
            for (int i = 0; i < all; i++)
            {
                var dot = Dot(DotSize, PlayerUtils.GetTeamColor(team), fromTheRight ? all - 1 - i < standing : i < standing);
                dot.style.marginLeft = dot.style.marginRight = DotGap;
                row.Add(dot);
            }
        }

        // ---- the next zone ----

        private static void ShowCountdown()
        {
            int left = SuddenDeathClock.UntilNextZone;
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

            if (place >= 0 && Time.unscaledTime < outUntil) Fill("YOU'RE OUT", Color.white, ToastTone.Error, howOut);
            else if (line != null) Fill(line, Warning, ToastTone.Warning, "Cross it and you're out.");
            else if (Time.unscaledTime < newsUntil) Fill(news, newsColor, newsTone, newsDetail ?? $"{game.BlueScore} - {game.RedScore}");
            else if (place >= 0)
            {
                var watched = TeamCamera.Watching;
                Fill(watched ? "WATCHING " + Inked(PlayerUtils.GetDisplayName(watched).ToUpper(), watched.Team) : "YOU'RE OUT", Color.white, ToastTone.Error,
                    game.IsOvertime ? "You're back next round."
                        : place == 0 ? "You're next. One goal by your team brings you back."
                        : $"You're {Ordinal(place + 1)} in line. Every goal by your team brings one player back.",
                    TeamCamera.Choices > 1 ? "LEFT CLICK: NEXT PLAYER    RIGHT CLICK: PREVIOUS" : null);
            }
            else if (plays && game.Phase == GamePhase.FaceOff && game.Period <= 1)
                Fill("DODGEBALL", Color.white, ToastTone.Info, "Hit them with a ball. Stay between the centre line and your back line.");
            else Show(card, false);
        }

        private static void Fill(string head, Color color, ToastTone tone, string body, string more = null)
        {
            Show(card, true);
            Glass.SetTone(cardGlass, tone);
            title.text = head;
            title.style.color = color;
            detail.text = body;
            Show(hint, more != null);
            if (more != null) hint.text = more;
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

        internal static string Ordinal(int n)
        {
            string ending = n % 100 / 10 == 1 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th";
            return n + ending;
        }

        private static Player Find(ulong id) => id == 0 ? null : PlayerRegistry.GetPlayers().FirstOrDefault(p => p.NetworkObjectId == id);
        private static string Capital(string text) => char.ToUpper(text[0]) + text.Substring(1);

        /// <summary>Without the number, unless the name is hidden and that is all there is to tell them apart.</summary>
        private static string NameOf(Player player)
        {
            if (!player) return "SOMEONE";
            string name = PlayerUtils.IsIdentityHidden(player.SteamId) ? PlayerUtils.GetDisplayName(player) : player.Username;
            if (name.Length > LongestName) name = name.Substring(0, char.IsHighSurrogate(name[LongestName - 3]) ? LongestName - 4 : LongestName - 2).TrimEnd() + "..";
            return Inked(name.ToUpper(), player.Team);
        }

        /// <summary>The team's colour, but lighter: names have to be readable on thin glass over a brown floor and a red wall.</summary>
        private static Color Ink(PlayerTeam team)
        {
            Color.RGBToHSV(PlayerUtils.GetTeamColor(team), out float hue, out float saturation, out _);
            return Color.HSVToRGB(hue, saturation * 0.7f, 1f);
        }

        private static string Inked(string text, PlayerTeam team) => StringUtils.WrapInColor(text, "#" + ColorUtility.ToHtmlStringRGB(Ink(team)));

        // ---- building it ----

        private static void Build()
        {
            root = new VisualElement { name = "Dodgeball" };
            Stretch(root);

            dots = Centred(root);
            dots.style.top = 118;
            var glass = Glass.Panel(out var outer, 4, 8);
            glass.style.borderLeftWidth = 0;    // a stripe on one side only would push the rest over
            blueDots = Row();
            redDots = Row();
            blueDots.style.marginRight = redDots.style.marginLeft = 6;
            blueDots.style.justifyContent = Justify.FlexEnd;
            var both = Row();
            both.Add(blueDots);
            both.Add(redDots);
            glass.Add(both);
            dots.Add(outer);

            countdown = Centred(root);
            countdown.style.top = 148;
            countdownGlass = Glass.Panel(out outer, 4, 10);
            countdownGlass.style.flexDirection = FlexDirection.Row;
            countdownGlass.style.alignItems = Align.Center;
            Text(countdownGlass, FeedSize).text = "NEXT ZONE CLOSES IN";
            seconds = Text(countdownGlass, TitleSize);
            seconds.style.color = Warning;
            seconds.style.marginLeft = 8;
            seconds.style.minWidth = 32;        // so that the rest stays where it is
            countdown.Add(outer);

            feed = new VisualElement();
            feed.style.position = Position.Absolute;
            feed.style.top = FeedTop;
            feed.style.right = feedRight = FeedMargin;
            feed.style.alignItems = Align.FlexEnd;
            root.Add(feed);

            card = Centred(root);
            card.style.bottom = Length.Percent(17);
            cardGlass = Glass.Panel(out outer, 5, 12);
            cardGlass.style.flexDirection = FlexDirection.Column;
            cardGlass.style.alignItems = Align.Center;
            title = Text(cardGlass, TitleSize);
            detail = Text(cardGlass, DetailSize);
            detail.style.color = Quiet;
            hint = Text(cardGlass, HowSize);
            hint.style.color = Quiet;
            hint.style.opacity = 0.75f;
            hint.style.marginTop = 4;
            card.Add(outer);

            IgnoreMouse(root);
        }

        private static void IgnoreMouse(VisualElement part)
        {
            part.pickingMode = PickingMode.Ignore;
            foreach (var element in part.Query<VisualElement>().ToList()) element.pickingMode = PickingMode.Ignore;
        }

        /// <summary>A row across the whole screen with its content in the middle.</summary>
        private static VisualElement Centred(VisualElement parent)
        {
            var row = Row();
            row.style.position = Position.Absolute;
            row.style.left = row.style.right = 0;
            row.style.justifyContent = Justify.Center;
            parent.Add(row);
            return row;
        }

        private static void Show(VisualElement element, bool on) => element.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        private static VisualElement Row()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            return row;
        }

        private static Label Text(VisualElement panel, int size)
        {
            var label = Glass.Label(panel, "", size);
            panel.Add(label);
            return label;
        }

        private static VisualElement Dot(float size, Color color, bool filled)
        {
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.style.width = dot.style.height = size;
            Round(dot, size / 2f);
            dot.style.backgroundColor = filled ? color : new Color(0f, 0f, 0f, 0.45f);
            var edge = filled ? new Color(1f, 1f, 1f, 0.85f) : new Color(color.r, color.g, color.b, 0.7f);
            dot.style.borderTopColor = dot.style.borderBottomColor = dot.style.borderLeftColor = dot.style.borderRightColor = edge;
            dot.style.borderTopWidth = dot.style.borderBottomWidth = dot.style.borderLeftWidth = dot.style.borderRightWidth = 1;
            return dot;
        }

        private static void Round(VisualElement element, float radius) =>
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;

        private static void Stretch(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = element.style.top = element.style.bottom = 0;
        }
    }
}
