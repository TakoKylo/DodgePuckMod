using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Dodgeball.HudKit;

namespace Dodgeball
{
    /// <summary>
    /// What the mod adds to the screen. Both games have the news about players (top right) and a card with what matters
    /// just now (below the middle), and each has its own parts under the scoreboard: <see cref="DodgeHud"/> and
    /// <see cref="VolleyHud"/>. All of it is on the glass of the game's own toasts, and the news about players are toasts.
    /// </summary>
    internal static class Hud
    {
        private const float FeedSeconds = 6f, NewsSeconds = 3f;
        private const int FeedLines = 6;
        private const float FeedTop = 170f;         // below the dots
        private const float FeedMargin = 24f, FeedWidth = 380f, FeedHeight = 180f;

        private static VisualElement root, feed, card, cardGlass;
        private static readonly List<Toast> lines = new List<Toast>();
        private static Label title, detail, hint;
        private static float feedRight;
        private static Game last;

        private static string news, newsDetail, newsHint;
        private static Color newsColor;
        private static ToastTone newsTone;
        private static float newsUntil;

        public static bool IsUp => root != null;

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
            var now = Playing.Now;
            if (now != last && now != Game.None)
            {
                // From one to the other. Whoever comes in is told by the first round.
                Forget();
                if (last == Game.Volleyball) DodgeHud.Introduce();
                if (now == Game.Volleyball) VolleyHud.Introduce();
                last = now;
            }
            bool on = now != Game.None && GlobalStateManager.UIPhase == UIPhase.Playing && SettingsManager.ShowGameUserInterface;
            Show(root, on);
            if (!on) return;
            DodgeHud.Tick(now == Game.Dodgeball);
            VolleyHud.Tick(now == Game.Volleyball);
            PlaceFeed();
        }

        public static void Remove()
        {
            Forget();
            root?.RemoveFromHierarchy();
            root = null;
        }

        /// <summary>The server is gone, or the mode is another one: what comes next is new.</summary>
        public static void Leave() => last = Game.None;

        private static void Forget()
        {
            foreach (var line in lines)
            {
                line.VisualElement.RemoveFromHierarchy();
                line.Dispose();
            }
            lines.Clear();
            newsUntil = 0f;
            DodgeHud.Forget();
            VolleyHud.Forget();
        }

        // ---- the card ----

        /// <summary>News for everybody, on the card for some seconds.</summary>
        public static void Tell(string text, string more, Color color, ToastTone tone, float seconds = NewsSeconds, string below = null)
        {
            news = text;
            newsDetail = more;
            newsHint = below;
            newsColor = color;
            newsTone = tone;
            newsUntil = Time.unscaledTime + seconds;
        }

        /// <summary>Puts the news on the card, if there are any.</summary>
        /// <param name="otherwise">What it says below them if they have nothing more to say.</param>
        public static bool TellNews(string otherwise)
        {
            if (Time.unscaledTime >= newsUntil) return false;
            Fill(news, newsColor, newsTone, newsDetail ?? otherwise, newsHint);
            return true;
        }

        public static void Fill(string head, Color color, ToastTone tone, string body, string more = null)
        {
            Show(card, true);
            Glass.SetTone(cardGlass, tone);
            title.text = head;
            title.style.color = color;
            detail.text = body;
            Show(hint, more != null);
            if (more != null) hint.text = more;
        }

        public static void NoCard() => Show(card, false);

        // ---- the news about players ----

        /// <summary>One toast: who did it to whom, with the ball in between, or only who it happened to. Then how, in smaller letters.</summary>
        public static void AddLine(ToastTone tone, string first, string second, string how)
        {
            var toast = Glass.Toast(first, tone, NameSize, out var panel);
            if (second != null)
            {
                var dot = Dot(DotSize, Playing.BallColor, true);
                dot.style.marginLeft = dot.style.marginRight = 7;
                panel.Add(dot);
                panel.Add(Glass.Label(panel, second, NameSize));
            }
            var words = Glass.Label(panel, how, SmallSize);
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

        // ---- building it ----

        private static void Build()
        {
            root = new VisualElement { name = "Dodgeball" };
            Stretch(root);
            DodgeHud.Build(root);
            VolleyHud.Build(root);

            feed = new VisualElement();
            feed.style.position = Position.Absolute;
            feed.style.top = FeedTop;
            feed.style.right = feedRight = FeedMargin;
            feed.style.alignItems = Align.FlexEnd;
            root.Add(feed);

            card = Centred(root);
            card.style.bottom = Length.Percent(17);
            cardGlass = Glass.Panel(out var outer, 5, 12);
            cardGlass.style.flexDirection = FlexDirection.Column;
            cardGlass.style.alignItems = Align.Center;
            title = Text(cardGlass, TitleSize);
            detail = Text(cardGlass, DetailSize);
            detail.style.color = Quiet;
            hint = Text(cardGlass, SmallSize);
            hint.style.color = Quiet;
            hint.style.opacity = 0.75f;
            hint.style.marginTop = 4;
            card.Add(outer);

            IgnoreMouse(root);
        }
    }
}
