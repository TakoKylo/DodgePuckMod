using HarmonyLib;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>Dodgeball has no goalies, so the spot isn't offered. The server refuses it anyway.</summary>
    [HarmonyPatch(typeof(UIPositionSelect), "UpdatePosition")]
    internal static class PositionSpots
    {
        private static void Postfix(PlayerPosition playerPosition, VisualElement visualElement)
        {
            if (Wire.State.Active && playerPosition.Role == PlayerRole.Goalie) UIUtils.SetShown(visualElement, false);
        }

        /// <summary>The screen only looks again when something it knows of changes, and the mode isn't.</summary>
        public static void Redraw()
        {
            var screen = UnityEngine.Object.FindAnyObjectByType<UIPositionSelect>();
            if (screen) AccessTools.Method(typeof(UIView), "MarkDirty").Invoke(screen, null);
        }
    }
}
