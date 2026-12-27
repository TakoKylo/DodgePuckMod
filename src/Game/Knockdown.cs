using System;
using System.Collections.Generic;
using System.Reflection;
using DG.Tweening;
using HarmonyLib;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>Server: puts skaters on the floor with the game's own fall, and keeps them there.</summary>
    internal static class Knockdown
    {
        private static readonly HashSet<PlayerBody> Down = new HashSet<PlayerBody>();
        private static readonly MethodInfo SlipMethod = AccessTools.Method(typeof(PlayerBody), "Slip")
            ?? throw new MissingMethodException(nameof(PlayerBody), "Slip");
        private static readonly FieldInfo RecoveryField = AccessTools.Field(typeof(PlayerBody), "balanceRecoveryTween")
            ?? throw new MissingFieldException(nameof(PlayerBody), "balanceRecoveryTween");

        public static bool IsDown(PlayerBody body) => Down.Contains(body);

        /// <param name="push">Change of speed at chest height, in m/s, so they fall away from what hit them.</param>
        public static void Put(PlayerBody body, Vector3 push)
        {
            if (!body || !Down.Add(body)) return;
            if (body.HasFallen) StopRecovery(body);      // already on the floor from a check, and getting up
            else if (!body.HasSlipped) SlipMethod.Invoke(body, null);
            body.Rigidbody.AddForceAtPosition(push, body.Rigidbody.worldCenterOfMass + body.transform.up * 0.5f, ForceMode.VelocityChange);
        }

        /// <summary>Forgets a body that is going away. It does not stand it up: revived players get a new one.</summary>
        public static void Forget(PlayerBody body) => Down.Remove(body);

        public static void Clear() => Down.Clear();

        private static void StopRecovery(PlayerBody body)
        {
            ((Tween)RecoveryField.GetValue(body))?.Kill();
            body.KeepUpright.Balance = 0f;
        }

        // Fall() starts the five seconds of getting back up.
        [HarmonyPatch(typeof(PlayerBody), "Fall")]
        private static class StayDown
        {
            private static void Postfix(PlayerBody __instance)
            {
                if (Down.Count > 0 && Down.Contains(__instance)) StopRecovery(__instance);
            }
        }

        // A body that a collision happens to tip upright is still out.
        [HarmonyPatch(typeof(PlayerBody), "StandUp")]
        private static class NoStandingUp
        {
            private static bool Prefix(PlayerBody __instance) => Down.Count == 0 || !Down.Contains(__instance);
        }
    }
}
