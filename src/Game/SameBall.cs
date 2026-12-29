using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Server: keeps a ball the way the game and this mode made it. Competitive Adjustments lets a server tune its
    /// pucks for hockey: how large and heavy they are, how they fly, spin and fall, even that they are balls, of
    /// its own kind. It does that to every puck there is, also to one that has become a dodgeball.
    /// </summary>
    internal sealed class SameBall : MonoBehaviour
    {
        // The game's settings of a puck: how fast it may get, how it turns, what a net does to it.
        private static readonly FieldInfo[] Settings = typeof(Puck).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(field => field.IsDefined(typeof(SerializeField)) && field.FieldType.IsValueType).ToArray();

        private Puck puck;
        private object[] settings;
        private float mass, drag, spinDrag, fastestSpin;

        /// <summary>When the puck appears, which other mods hear of a moment later.</summary>
        private void Awake()
        {
            puck = GetComponent<Puck>();
            settings = Settings.Select(field => field.GetValue(puck)).ToArray();
            var body = puck.Rigidbody;
            (mass, drag, spinDrag, fastestSpin) = (body.mass, body.linearDamping, body.angularDamping, body.maxAngularVelocity);
        }

        /// <summary>They are done with it now, and it hasn't moved yet.</summary>
        private void Start()
        {
            for (int i = 0; i < Settings.Length; i++) Settings[i].SetValue(puck, settings[i]);
            var body = puck.Rigidbody;
            (body.mass, body.linearDamping, body.angularDamping, body.maxAngularVelocity) = (mass, drag, spinDrag, fastestSpin);
            // This one can take away most of the speed that a stick gives it.
            foreach (var part in GetComponents<MonoBehaviour>())
                if (part.GetType().Name == "PuckAdvancedPhysicsBehaviour") Destroy(part);
        }

        /// <summary>Whenever a setting changes, all pucks get their size again, and a second ball if they are to be balls.</summary>
        private void FixedUpdate()
        {
            if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
            if (TryGetComponent<SphereCollider>(out var second) && second.enabled) second.enabled = false;
        }

        /// <summary>
        /// The air and gravity are different in every step, right after the game's own part of it. So that is where
        /// this looks what the ball does, before anyone else, and puts it back after them.
        /// </summary>
        [HarmonyPatch(typeof(Puck), "FixedUpdate")]
        private static class EveryStep
        {
            private static Vector3 velocity, force;
            private static float drag;
            private static bool falls;

            [HarmonyPostfix, HarmonyPriority(Priority.First)]
            private static void Look(Puck __instance)
            {
                if (!__instance.TryGetComponent<SameBall>(out _)) return;
                var body = __instance.Rigidbody;
                (velocity, force, drag, falls) = (body.linearVelocity, body.GetAccumulatedForce(), body.linearDamping, body.useGravity);
            }

            // Only what is different: a ball that lies there would wake up from it.
            [HarmonyPostfix, HarmonyPriority(Priority.Last)]
            private static void PutBack(Puck __instance)
            {
                if (!__instance.TryGetComponent<SameBall>(out _)) return;
                var body = __instance.Rigidbody;
                if (body.linearDamping != drag) body.linearDamping = drag;
                if (body.useGravity != falls) body.useGravity = falls;
                if (body.linearVelocity != velocity) body.linearVelocity = velocity;
                var added = body.GetAccumulatedForce() - force;
                if (added != Vector3.zero) body.AddForce(-added);
            }
        }
    }
}
