using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// What you see while you are out: a teammate who is still in, from behind. The mouse looks around
    /// them, and a click goes on to the next. It steers the game's own spectator camera, which the server
    /// gives to whoever is out. The spectators' team keeps the free one.
    /// </summary>
    [HarmonyPatch(typeof(SpectatorCamera), "Update")]
    internal static class TeamCamera
    {
        private const float Distance = 4.2f;
        private const float AboveSkates = 1.75f;        // what it turns around, just over their head
        private const float FromWalls = 0.4f;
        private const float LowestPitch = -15f, HighestPitch = 75f, FirstPitch = 14f;
        private const float GlideSeconds = 0.4f;        // from one player to the next
        private const float StayWhenOut = 1f;           // on someone who just went down

        private static SpectatorCamera steered;
        private static float yaw, pitch;
        private static Vector3 focus, glideFrom;
        private static float glideSince, outSince;

        /// <summary>The teammate on the screen, or null when you aren't watching anyone.</summary>
        public static Player Watching { get; private set; }

        /// <summary>How many there are to choose from.</summary>
        public static int Choices { get; private set; }

        // The free camera stands still while this one runs, which waits until everybody has moved.
        private static bool Prefix(SpectatorCamera __instance) => !IsOurs(__instance);

        private static bool IsOurs(SpectatorCamera camera)
        {
            var me = PlayerRegistry.LocalPlayer;
            return Wire.State.Active && me && PlayerUtils.IsPlayingTeam(me.Team) && camera && camera == me.SpectatorCamera && camera.IsEnabled;
        }

        /// <summary>At the end of every frame.</summary>
        public static void Tick()
        {
            var me = PlayerRegistry.LocalPlayer;
            var camera = me ? me.SpectatorCamera : null;
            if (!IsOurs(camera))
            {
                Stop();
                return;
            }
            if (camera != steered) Start(camera, me);
            Choose(me, Look());
            Place();
        }

        public static void Stop()
        {
            steered = null;
            Watching = null;
            Choices = 0;
        }

        private static void Start(SpectatorCamera camera, Player me)
        {
            steered = camera;
            Watching = null;
            // Towards the other team, from above where you went down.
            yaw = me.Team == PlayerTeam.Blue ? 180f : 0f;
            pitch = FirstPitch;
            var at = camera.transform.position + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * Distance;
            focus = new Vector3(at.x, Arena.FloorY + AboveSkates, at.z);
        }

        /// <summary>Turns with the mouse. Returns 1 to go to the next player, -1 to go back.</summary>
        private static int Look()
        {
            if (GlobalStateManager.UIState.IsMouseRequired) return 0;
            var look = InputManager.StickAction.ReadValue<Vector2>() * SettingsManager.LookSensitivity;
            if (!float.IsNaN(look.x)) yaw = Mathf.Repeat(yaw + look.x, 360f);
            if (!float.IsNaN(look.y)) pitch = Mathf.Clamp(pitch - look.y, LowestPitch, HighestPitch);
            if (InputManager.ClickAction.WasPressedThisFrame() || InputManager.TurnRightAction.WasPressedThisFrame()) return 1;
            return InputManager.RightClickAction.WasPressedThisFrame() || InputManager.TurnLeftAction.WasPressedThisFrame() ? -1 : 0;
        }

        private static void Choose(Player me, int step)
        {
            var choices = PlayerRegistry.GetPlayersByTeam(me.Team).Where(p => p && p != me && p.PlayerBody && !IsOut(p)).OrderBy(p => p.NetworkObjectId).ToList();
            Choices = choices.Count;
            int now = choices.IndexOf(Watching);
            if (now >= 0)
            {
                outSince = Time.unscaledTime;
                if (step != 0 && choices.Count > 1) Watch(choices[(now + step + choices.Count) % choices.Count]);
                return;
            }
            // See them go down, unless you want to move on. When they were the last there is nobody to move on to.
            bool stays = Watching && Watching.PlayerBody && step == 0 && Time.unscaledTime - outSince < StayWhenOut;
            if (!stays && choices.Count > 0) Watch(Nearest(choices));
        }

        private static bool IsOut(Player player) => Array.IndexOf(Wire.State.Out, player.NetworkObjectId) >= 0;

        private static Player Nearest(List<Player> players) => players.OrderBy(p => (p.PlayerBody.transform.position - focus).sqrMagnitude).First();

        private static void Watch(Player player)
        {
            Watching = player;
            glideFrom = focus;
            glideSince = outSince = Time.unscaledTime;
        }

        private static void Place()
        {
            if (Watching && Watching.PlayerBody)
            {
                float glide = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - glideSince) / GlideSeconds);
                focus = Vector3.Lerp(glideFrom, Watching.PlayerBody.transform.position + Vector3.up * AboveSkates, glide);
            }
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var back = rotation * Vector3.back;
            steered.transform.SetPositionAndRotation(focus + back * Room(back), rotation);
        }

        /// <summary>How far back it can go before it is in a wall or the floor.</summary>
        private static float Room(Vector3 back)
        {
            Vector3 from = Arena.ToCourt(focus), way = Arena.WayOnCourt(back);
            float room = Mathf.Min(Distance, Mathf.Min(Until(from.x, way.x, Court.HalfWidth - FromWalls), Until(from.z, way.z, Court.HalfLength - FromWalls)));
            if (way.y < 0f) room = Mathf.Min(room, (from.y - FromWalls) / -way.y);
            return Mathf.Max(0.2f, room);
        }

        private static float Until(float from, float way, float wall) =>
            Mathf.Abs(way) < 0.001f ? float.MaxValue : (wall - from * Mathf.Sign(way)) / Mathf.Abs(way);
    }
}
