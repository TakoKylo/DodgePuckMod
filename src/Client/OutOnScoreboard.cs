using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>Greys out whoever is out on the scoreboard, until they are back in.</summary>
    [HarmonyPatch(typeof(UIScoreboard), "Render")]
    internal static class OutOnScoreboard
    {
        private const float Faded = 0.45f;
        private static readonly Color Grey = new Color(0.6f, 0.6f, 0.6f);

        private static readonly AccessTools.FieldRef<UIScoreboard, TableRows<Player>> Rows = AccessTools.FieldRefAccess<UIScoreboard, TableRows<Player>>("playerRows");
        private static readonly System.Action<UIView> MarkDirty = AccessTools.MethodDelegate<System.Action<UIView>>(AccessTools.Method(typeof(UIView), "MarkDirty"));

        // What the greyed parts looked like, as other mods colour them too.
        private static readonly List<(VisualElement row, StyleFloat opacity)> rows = new List<(VisualElement, StyleFloat)>();
        private static readonly List<(Label label, StyleColor color)> labels = new List<(Label, StyleColor)>();

        /// <summary>Has it drawn again, now if it is open or else when it opens.</summary>
        public static void Refresh()
        {
            var scoreboard = Object.FindAnyObjectByType<UIScoreboard>(FindObjectsInactive.Include);
            if (scoreboard) MarkDirty(scoreboard);
        }

        [HarmonyPriority(Priority.First)]
        private static void Prefix() => Restore();

        [HarmonyPriority(Priority.Last)]
        private static void Postfix(UIScoreboard __instance)
        {
            if (!Wire.State.Active) return;
            foreach (var player in PlayerRegistry.GetPlayers())
            {
                if (!player || System.Array.IndexOf(Wire.State.Out, player.NetworkObjectId) < 0 || !Rows(__instance).TryGetRow(player, out var row)) continue;
                rows.Add((row, row.style.opacity));
                row.style.opacity = Faded;
                foreach (var label in row.Query<Label>().ToList())
                {
                    labels.Add((label, label.style.color));
                    label.style.color = Grey;
                }
            }
        }

        public static void Restore()
        {
            foreach (var (row, opacity) in rows) row.style.opacity = opacity;
            foreach (var (label, color) in labels) label.style.color = color;
            rows.Clear();
            labels.Clear();
        }
    }
}
