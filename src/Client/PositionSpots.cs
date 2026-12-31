using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>
    /// The screen for choosing a position. Dodgeball and volleyball have no goalies, so that spot isn't offered. The server
    /// refuses it anyway. Its buttons are at the positions' starting places, and those are where the server had them when
    /// this player came in: it doesn't tell when it moves them for another mode. In volleyball they are so close together
    /// that it has to be right, there and afterwards.
    /// </summary>
    [HarmonyPatch(typeof(UIPositionSelect), "UpdatePosition")]
    internal static class PositionSpots
    {
        private static readonly Dictionary<PlayerPosition, Vector3> placed = new Dictionary<PlayerPosition, Vector3>();     // in the level

        // Those of whoever hosts the game are the real ones, and in their place.
        private static bool IsServer => NetworkManager.Singleton && NetworkManager.Singleton.IsServer;

        private static void Postfix(PlayerPosition playerPosition, VisualElement visualElement)
        {
            if (Playing.Either && playerPosition.Role == PlayerRole.Goalie) UIUtils.SetShown(visualElement, false);
        }

        /// <summary>The screen only looks again when something it knows of changes, and the mode isn't.</summary>
        public static void Redraw()
        {
            var screen = Object.FindAnyObjectByType<UIPositionSelect>();
            if (screen) AccessTools.Method(typeof(UIView), "MarkDirty").Invoke(screen, null);
        }

        /// <summary>To where people start in volleyball.</summary>
        public static void Place(VolleyCourt court)
        {
            if (IsServer) return;
            foreach (var position in PlayerRegistry.GetPlayerPositions())
            {
                if (!PlayerUtils.IsPlayingTeam(position.Team)) continue;
                var own = position.transform;
                var (name, place) = HockeyStarts.Of(position);
                own.position = Arena.ToWorld(court.StartOf(name, position.Team, Arena.ToCourt(own.parent ? own.parent.TransformPoint(place) : place)));
                placed[position] = own.localPosition;
            }
        }

        /// <summary>Every frame: baseball, for one, puts hockey's back when this mode has begun already.</summary>
        public static void Tick()
        {
            foreach (var one in placed)
                if (one.Key && one.Key.transform.localPosition != one.Value) one.Key.transform.localPosition = one.Value;
        }

        /// <summary>
        /// All of them, not only those that were moved here: for whoever came in during one of our games they have been in
        /// its places from the start.
        /// </summary>
        public static void PutBack()
        {
            placed.Clear();
            if (IsServer) return;
            foreach (var position in PlayerRegistry.GetPlayerPositions())
                if (position && PlayerUtils.IsPlayingTeam(position.Team)) position.transform.localPosition = HockeyStarts.Of(position).Place;
        }
    }

    /// <summary>
    /// Where the positions are in hockey, and what they are called. That is how the level comes, before the server says
    /// where it has them now. Baseball gives them other names as well.
    /// </summary>
    [HarmonyPatch(typeof(PlayerPosition), "Awake")]
    internal static class HockeyStarts
    {
        private static readonly Dictionary<PlayerPosition, (string Name, Vector3 Place)> known = new Dictionary<PlayerPosition, (string Name, Vector3 Place)>();

        private static void Postfix(PlayerPosition __instance)
        {
            foreach (var gone in known.Keys.Where(position => !position).ToList()) known.Remove(gone);
            known[__instance] = Now(__instance);
        }

        private static (string Name, Vector3 Place) Now(PlayerPosition position) => (position.Name, position.transform.localPosition);

        /// <summary>It isn't known if the mod was switched on after the level was loaded. Then it is the way it is now.</summary>
        public static (string Name, Vector3 Place) Of(PlayerPosition position)
        {
            if (!known.TryGetValue(position, out var hockey)) known[position] = hockey = Now(position);
            return hockey;
        }
    }
}
