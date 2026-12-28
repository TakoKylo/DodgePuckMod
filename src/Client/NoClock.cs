using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Dodgeball
{
    /// <summary>
    /// Sudden death goes on until somebody wins, so there is no clock to show. It is hidden on the game's
    /// scoreboard, and on the broadcast one of the Scoreboard mod for whoever has that.
    /// </summary>
    internal static class NoClock
    {
        private const float LookEvery = 0.5f;

        private const string Field = "timeLabel";     // both call it that

        private static readonly Type[] boards = new Type[2];
        private static readonly VisualElement[] hidden = new VisualElement[2];
        private static bool on;
        private static float nextLook;

        public static void Tick()
        {
            var game = GlobalStateManager.GameState;
            bool wanted = Wire.State.Active && game.Phase == GamePhase.Play && game.IsOvertime;
            if (!wanted)
            {
                if (on) Restore();
                return;
            }
            // They make new labels now and then.
            if (on && Time.unscaledTime < nextLook) return;
            if (!on)
            {
                boards[0] = typeof(UIGameState);
                boards[1] = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("CustomScoreboard.UI.CustomBroadcastScoreboard")).FirstOrDefault(t => t != null);
            }
            on = true;
            nextLook = Time.unscaledTime + LookEvery;
            for (int i = 0; i < boards.Length; i++)
            {
                var label = Find(boards[i]);
                if (label == hidden[i]) continue;
                Show(hidden[i]);
                hidden[i] = label;
                if (label != null) label.style.visibility = Visibility.Hidden;
            }
        }

        public static void Restore()
        {
            on = false;
            for (int i = 0; i < hidden.Length; i++)
            {
                Show(hidden[i]);
                hidden[i] = null;
            }
        }

        private static void Show(VisualElement label)
        {
            if (label != null) label.style.visibility = StyleKeyword.Null;
        }

        private static VisualElement Find(Type type)
        {
            if (type == null || !typeof(Object).IsAssignableFrom(type)) return null;
            var owner = Object.FindAnyObjectByType(type, FindObjectsInactive.Include);
            return owner ? AccessTools.Field(type, Field)?.GetValue(owner) as VisualElement : null;
        }
    }
}
