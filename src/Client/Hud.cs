using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>
    /// What dodgeball adds to the screen: who is still standing (a dot per player under the scoreboard),
    /// who hit whom (top right), and a card with the round news and what being out means for you.
    /// </summary>
    internal static class Hud
    {
        private const float FeedSeconds = 6f;
        private const float NewsSeconds = 3f;
        private const int FeedLines = 6;
        private const float WarningDistance = 1.5f;

        private static readonly Color Panel = new Color(0.07f, 0.08f, 0.1f, 0.78f);
        private static readonly Color Rubber = new Color(0.8f, 0.24f, 0.2f);
        private static readonly Color Warning = new Color(1f, 0.83f, 0.3f);

        private static VisualElement root, blueDots, redDots, feed, card;
        private static Label title, detail;
        private static string dotsShown;

        private static string news, newsDetail;
        private static Color newsColor;
        private static float newsUntil;

        public static void Tick()
        {
            var screen = Managers.UI ? Managers.UI.RootVisualElement : null;
            if (screen == null) return;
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
            ShowCard();
        }

        public static void Remove()
        {
            root?.RemoveFromHierarchy();
            root = null;
            dotsShown = null;
        }

        // ---- news ----

        public static void Report(GameEvent happening)
        {
            if (root == null) return;
            var subject = Find(happening.Subject);
            var other = Find(happening.Other);
            switch (happening.What)
            {
                case Happening.Hit:
                    AddLine(NameOf(other), NameOf(subject), ball: true);
                    break;
                case Happening.CrossedCentre:
                    AddLine(NameOf(subject), "crossed the centre line");
                    break;
                case Happening.CrossedBackLine:
                    AddLine(NameOf(subject), "crossed the back line");
                    break;
                case Happening.Revived:
                    AddLine(NameOf(subject), other ? "is back in, thanks to " + NameOf(other) : "is back in");
                    break;
                case Happening.RoundWon:
                    Tell(happening.Team == PlayerTeam.Blue ? "BLUE WINS THE ROUND" : "RED WINS THE ROUND", null, PlayerUtils.GetTeamColor(happening.Team));
                    break;
                case Happening.RoundDrawn:
                    Tell("ROUND DRAWN", "Nobody gets the point.", Color.white);
                    break;
                case Happening.SuddenDeath:
                    Tell("SUDDEN DEATH", "No more revivals, and the back lines are closing in.", Warning);
                    break;
            }
        }

        private static void Tell(string text, string more, Color color)
        {
            news = text;
            newsDetail = more;
            newsColor = color;
            newsUntil = Time.unscaledTime + NewsSeconds;
        }

        private static void AddLine(string first, string second, bool ball = false)
        {
            var line = Row();
            line.style.backgroundColor = Panel;
            line.style.marginBottom = 4;
            Pad(line, 5, 12);
            Round(line, 4);
            line.Add(Text(first, 18));
            if (ball)
            {
                var dot = Dot(14, Rubber, true);
                dot.style.marginLeft = dot.style.marginRight = 9;
                line.Add(dot);
            }
            else second = " " + second;
            line.Add(Text(second, 18));
            feed.Add(line);
            while (feed.childCount > FeedLines) feed.RemoveAt(0);
            line.schedule.Execute(line.RemoveFromHierarchy).StartingIn((long)(FeedSeconds * 1000f));
        }

        // ---- who is standing ----

        private static void ShowDots()
        {
            bool playing = GameplayUtils.IsGameInProgress(GlobalStateManager.GameState.Phase);
            Show(blueDots.parent, playing);
            if (!playing) return;
            var blue = Standing(PlayerTeam.Blue);
            var red = Standing(PlayerTeam.Red);
            string now = $"{blue.standing}/{blue.all} {red.standing}/{red.all}";
            if (now == dotsShown) return;
            dotsShown = now;
            Fill(blueDots, PlayerTeam.Blue, blue.standing, blue.all, true);
            Fill(redDots, PlayerTeam.Red, red.standing, red.all, false);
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
        private static void Fill(VisualElement row, PlayerTeam team, int standing, int all, bool fromTheRight)
        {
            row.Clear();
            for (int i = 0; i < all; i++)
            {
                var dot = Dot(16, PlayerUtils.GetTeamColor(team), fromTheRight ? all - 1 - i < standing : i < standing);
                dot.style.marginLeft = dot.style.marginRight = 3;
                row.Add(dot);
            }
        }

        // ---- what it means for you ----

        private static void ShowCard()
        {
            var me = PlayerRegistry.LocalPlayer;
            var game = GlobalStateManager.GameState;
            string head = null, body = null;
            var color = Color.white;
            if (Time.unscaledTime < newsUntil)
            {
                head = news;
                body = newsDetail ?? $"{game.BlueScore} - {game.RedScore}";
                color = newsColor;
            }
            if (me && PlayerUtils.IsPlayingTeam(me.Team))
            {
                if (head == null && game.Phase == GamePhase.FaceOff && game.Period <= 1)
                {
                    head = "DODGEBALL";
                    body = "Hit them with a ball. Stay between the centre line and your back line.";
                }
                else if (game.Phase == GamePhase.Play)
                {
                    int place = Teammates(me.Team).IndexOf(me.NetworkObjectId);
                    if (place >= 0)
                    {
                        head = "YOU'RE OUT";
                        body = game.IsOvertime ? "You're back next round."
                            : place == 0 ? "You're next. One goal by your team brings you back."
                            : $"{Ordinal(place + 1)} in line. Every goal by your team brings one player back.";
                    }
                    else if (me.PlayerBody)
                    {
                        // This can't wait for the news.
                        float depth = me.PlayerBody.transform.position.z * Court.Side(me.Team);
                        string line = depth < WarningDistance ? "CENTRE LINE" : depth > CourtView.BackLineNow - WarningDistance ? "BACK LINE" : null;
                        if (line != null)
                        {
                            head = line;
                            body = "Cross it and you're out.";
                            color = Warning;
                        }
                    }
                }
            }
            Show(card, head != null);
            if (head == null) return;
            title.text = head;
            title.style.color = color;
            detail.text = body;
        }

        private static List<ulong> Teammates(PlayerTeam team) => Wire.State.Out.Where(id => Find(id) is Player player && player && player.Team == team).ToList();

        private static string Ordinal(int n)
        {
            string ending = n % 100 / 10 == 1 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th";
            return n + ending;
        }

        private static Player Find(ulong id) => id == 0 ? null : PlayerRegistry.GetPlayers().FirstOrDefault(p => p.NetworkObjectId == id);
        private static string NameOf(Player player) => player ? PlayerUtils.WrapInTeamColor(PlayerUtils.GetDisplayName(player), player.Team) : "Someone";

        // ---- building it ----

        private static void Build()
        {
            root = new VisualElement { name = "Dodgeball" };
            Stretch(root);

            var dots = Row();
            dots.style.position = Position.Absolute;
            dots.style.top = 122;
            dots.style.left = dots.style.right = 0;
            dots.style.justifyContent = Justify.Center;
            blueDots = Row();
            redDots = Row();
            blueDots.style.marginRight = redDots.style.marginLeft = 14;
            // Equal halves, so the gap stays in the middle however many there are.
            foreach (var half in new[] { blueDots, redDots }) half.style.width = Length.Percent(40);
            blueDots.style.justifyContent = Justify.FlexEnd;
            dots.Add(blueDots);
            dots.Add(redDots);
            root.Add(dots);

            feed = new VisualElement();
            feed.style.position = Position.Absolute;
            feed.style.top = 160;       // below the dots, which a long line would reach on a narrow screen
            feed.style.right = 24;
            feed.style.alignItems = Align.FlexEnd;
            root.Add(feed);

            var bottom = Row();
            bottom.style.position = Position.Absolute;
            bottom.style.bottom = Length.Percent(17);
            bottom.style.left = bottom.style.right = 0;
            bottom.style.justifyContent = Justify.Center;
            card = new VisualElement();
            card.style.backgroundColor = Panel;
            card.style.alignItems = Align.Center;
            Pad(card, 10, 24);
            Round(card, 6);
            title = Text("", 26);
            detail = Text("", 17);
            detail.style.color = new Color(0.85f, 0.86f, 0.88f);
            detail.style.unityFontStyleAndWeight = FontStyle.Normal;
            card.Add(title);
            card.Add(detail);
            bottom.Add(card);
            root.Add(bottom);

            foreach (var element in root.Query<VisualElement>().ToList()) element.pickingMode = PickingMode.Ignore;
        }

        private static void Show(VisualElement element, bool on) => element.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        private static VisualElement Row()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            return row;
        }

        private static Label Text(string text, int size)
        {
            var label = new Label(text) { enableRichText = true, pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = Color.white;
            label.style.unityFontStyleAndWeight = FontStyle.Bold;
            label.style.whiteSpace = WhiteSpace.NoWrap;
            Pad(label, 0, 0);
            label.style.marginLeft = label.style.marginRight = label.style.marginTop = label.style.marginBottom = 0;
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
            dot.style.borderTopWidth = dot.style.borderBottomWidth = dot.style.borderLeftWidth = dot.style.borderRightWidth = 2;
            return dot;
        }

        private static void Pad(VisualElement element, float vertical, float horizontal)
        {
            element.style.paddingTop = element.style.paddingBottom = vertical;
            element.style.paddingLeft = element.style.paddingRight = horizontal;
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
