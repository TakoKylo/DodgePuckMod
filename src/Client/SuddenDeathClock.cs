using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Dodgeball
{
    /// <summary>
    /// Sudden death goes on until somebody wins, so there is no time to show. The scoreboard says SUDDEN
    /// DEATH in its place and goes on showing the round. So does the broadcast scoreboard of the
    /// Scoreboard mod, for whoever has that. The one thing there is a time for is when the next zone
    /// closes in: that is below the scoreboard (see <see cref="Hud"/>), and on the boards in the hall.
    /// </summary>
    [HarmonyPatch(typeof(UIGameState), "Render")]
    internal static class SuddenDeathClock
    {
        private const string Words = "SUDDEN DEATH", OnTwoLines = "SUDDEN\nDEATH";
        private const float LookEvery = 0.5f;
        private const float WidthUsed = 0.9f;       // so that it doesn't touch the edges of its box

        private static readonly Action<UIView> MarkDirty = AccessTools.MethodDelegate<Action<UIView>>(AccessTools.Method(typeof(UIView), "MarkDirty"));

        private static bool On
        {
            get
            {
                var game = GlobalStateManager.GameState;
                return Wire.State.Active && game.Phase == GamePhase.Play && game.IsOvertime;
            }
        }

        /// <summary>The first step of sudden death: seconds until the second, when everything closes in. Otherwise 0.</summary>
        public static int UntilNextZone => On && Wire.State.ClosingSince > 0
            ? Mathf.Max(0, Mathf.CeilToInt((float)(Wire.State.ClosingSince + Wire.State.Court.SidesAfter - Wire.Now))) : 0;

        // ---- the game's own ----

        private static void Postfix(Label ___timeLabel)
        {
            if (On) ___timeLabel.text = Words;
        }

        /// <summary>Has it written again. Without a clock running it isn't by itself, for somebody who joins just now.</summary>
        public static void Refresh()
        {
            var scoreboard = Object.FindAnyObjectByType<UIGameState>(FindObjectsInactive.Include);
            if (scoreboard) MarkDirty(scoreboard);
        }

        // ---- the boards in the hall, which only have room for numbers ----

        private static int onBoards;

        private static void CountDownInTheHall()
        {
            int left = UntilNextZone;
            if (left == onBoards) return;
            onBoards = left;
            // Once the round is over the game has written its own time there again.
            if (!On) return;
            foreach (var board in Object.FindObjectsByType<Scoreboard>()) board.SetTick(left);
        }

        // ---- the Scoreboard mod's ----

        private static bool on;
        private static Type board;
        private static float nextLook;
        private static Label clock, period;

        // What is on the clock, and what it looked like before.
        private static string words;
        private static StyleLength size;
        private static StyleEnum<WhiteSpace> wrap;

        /// <summary>After it has written its own, which it does whenever it is built anew.</summary>
        public static void Tick()
        {
            CountDownInTheHall();
            if (!On)
            {
                if (on) Restore();
                return;
            }
            if (!on)
            {
                on = true;
                nextLook = 0f;
                board = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CustomScoreboard.UI.CustomBroadcastScoreboard")).FirstOrDefault(t => t != null);
            }
            if (board == null || !typeof(Object).IsAssignableFrom(board)) return;
            if (Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + LookEvery;
                var owner = Object.FindAnyObjectByType(board, FindObjectsInactive.Include);
                period = Find(owner, "periodLabel");
                var now = Find(owner, "timeLabel");
                if (now != clock)
                {
                    GiveBack();
                    if (now != null) Take(now);
                }
            }
            if (clock != null) Write(clock, words);
            // It would say OT.
            if (period != null) Write(period, Hud.Ordinal(GlobalStateManager.GameState.Period).ToUpper());
        }

        public static void Restore()
        {
            on = false;
            GiveBack();
            period = null;
        }

        private static Label Find(Object owner, string field) => owner ? AccessTools.Field(board, field)?.GetValue(owner) as Label : null;

        private static void Write(Label label, string text)
        {
            if (label.text != text) label.text = text;
        }

        /// <summary>Its styles have boxes of every shape for the clock. The words go on one line or two, whichever can be larger.</summary>
        private static void Take(Label label)
        {
            float letters = label.resolvedStyle.fontSize;
            if (label.panel == null || !(letters > 0f) || !(label.layout.width > 0f)) return;     // not laid out yet
            Vector2 room = Room(label);
            float Fits(string text)
            {
                var needs = label.MeasureTextSize(text, 0f, VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
                return Mathf.Min(1f, room.x * WidthUsed / needs.x, room.y / needs.y);
            }
            float one = Fits(Words), two = Fits(OnTwoLines);
            bool onOne = one >= two * 0.9f;
            clock = label;
            words = onOne ? Words : OnTwoLines;
            size = label.style.fontSize;
            wrap = label.style.whiteSpace;
            label.style.fontSize = Mathf.Floor(letters * (onOne ? one : two));
            label.style.whiteSpace = WhiteSpace.NoWrap;
        }

        private static void GiveBack()
        {
            if (clock == null) return;
            clock.style.fontSize = size;
            clock.style.whiteSpace = wrap;
            // It only writes a time that isn't the one it wrote last.
            if (clock.text == words) clock.text = TimeUtils.FormatClock(GlobalStateManager.GameState.Tick);
            clock = null;
        }

        /// <summary>How large a text may be there: what it has now, and what the others in the same box leave over.</summary>
        private static Vector2 Room(Label label)
        {
            var own = label.contentRect.size;
            var box = label.parent;
            var style = label.resolvedStyle;
            if (box == null || style.position == Position.Absolute) return own;
            bool isRow = box.resolvedStyle.flexDirection == FlexDirection.Row || box.resolvedStyle.flexDirection == FlexDirection.RowReverse;
            // Margins and padding of its own are not for text either.
            var room = box.contentRect.size - new Vector2(style.marginLeft + style.marginRight, style.marginTop + style.marginBottom) - (label.layout.size - own);
            foreach (var other in box.Children())
            {
                var its = other.resolvedStyle;
                if (other == label || its.position == Position.Absolute || its.display == DisplayStyle.None) continue;
                if (other.childCount == 0 && !(other is TextElement)) continue;      // it only keeps the others apart
                if (isRow) room.x -= other.layout.width + its.marginLeft + its.marginRight;
                else room.y -= other.layout.height + its.marginTop + its.marginBottom;
            }
            return Vector2.Max(own, room);
        }
    }
}
