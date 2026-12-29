using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace Dodgeball
{
    internal enum Surface { Floor, Wall, Post, Net, Stick, Ball, Body }

    /// <summary>
    /// What a ball sounds like when it knocks against something. The game does tell the clients of every knock,
    /// but a tenth of a second late (it waits for the hardest one of that time), and with the same sound for the
    /// floor, a stick, a body and another ball. So this goes by the jolts in the ball's speed, which is in every
    /// update of it, and looks what was next to it there. The game's own word is only for what that missed.
    /// </summary>
    internal sealed class Knocks
    {
        // How hard is the speed in m/s with which the two came together. Softer ones than this make no sound.
        private const float Softest = 1.2f, Hardest = 18f;

        // A ball comes off about as fast as it came, so its speed changes by this much for every m/s of that.
        private const float Bounce = 1.8f;

        // A stick can push for some updates, and all of that is one knock. It is heard this long after it began.
        private const float Gather = 0.02f;

        // From the game, volume 1 is this hard.
        private const float FullVolume = 30f;

        private const float HeadHeight = 1.7f, BodyRadius = 0.35f;

        // Whatever moves is somewhere else by the time the update is here: a swung stick by half a metre.
        private const float Reach = 0.6f;

        private static readonly AccessTools.FieldRef<SynchronizedAudio, List<AudioClip>> ClipsOf =
            AccessTools.FieldRefAccess<SynchronizedAudio, List<AudioClip>>("audioClips");
        private static readonly Dictionary<SynchronizedObject, Knocks> balls = new Dictionary<SynchronizedObject, Knocks>();
        private static readonly Dictionary<SynchronizedAudio, (Knocks Ball, Surface? Surface)> games = new Dictionary<SynchronizedAudio, (Knocks, Surface?)>();

        private readonly Puck puck;
        private readonly Action<Surface, Vector3, float> play;
        private AudioClip ring;                 // the game's own sound of a goal post

        // The last update, and when that was on the server's clock.
        private Vector3 at, speed;
        private double updatedAt = -1;

        private Vector3 push, pushedAt;         // by a stick, and not heard yet
        private float pushedSince;

        private Surface heard;                  // the last sound it made
        private float heardAt = -1f, heardHard;

        private static Vector3 clash;           // where two balls last met
        private static float clashAt = -1f;

        private static float Radius => Wire.State.Court.BallRadius;

        /// <summary>Null when the recordings are missing: then the game's knocks stay as they are.</summary>
        public static Knocks Of(Puck puck)
        {
            if (!Sounds.Loaded) return null;
            var knocks = new Knocks(puck, null);
            knocks.TakeOver();
            return knocks;
        }

        /// <param name="play">What to do with a knock: against what, where and how hard. Or null, to play it.</param>
        public Knocks(Puck puck, Action<Surface, Vector3, float> play)
        {
            this.puck = puck;
            this.play = play ?? Play;
        }

        /// <summary>From now on this ball's updates come here, and so does what the game would play for it.</summary>
        private void TakeOver()
        {
            if (puck.SynchronizedObject) balls[puck.SynchronizedObject] = this;
            foreach (var (name, surface) in new[] { ("Hit Ice", (Surface?)null), ("Hit Boards", Surface.Wall), ("Hit Goal Post", Surface.Post) })
            {
                var place = puck.transform.Find("Sounds/" + name);
                if (!place || !place.TryGetComponent<SynchronizedAudio>(out var audio)) continue;
                games[audio] = (this, surface);
                if (!Sounds.Mixer && place.TryGetComponent<AudioSource>(out var source)) Sounds.Mixer = source.outputAudioMixerGroup;
                if (surface == Surface.Post) ring = ClipsOf(audio).FirstOrDefault();
            }
        }

        public void Forget()
        {
            foreach (var gone in balls.Where(b => b.Value == this).Select(b => b.Key).ToList()) balls.Remove(gone);
            foreach (var gone in games.Where(g => g.Value.Ball == this).Select(g => g.Key).ToList()) games.Remove(gone);
        }

        /// <summary>Every frame.</summary>
        public void Tick()
        {
            if (push != Vector3.zero && Time.unscaledTime - pushedSince >= Gather) LetGo();
        }

        /// <summary>With every update from the server.</summary>
        public void Moved(Vector3 position, Vector3 velocity, double time)
        {
            float passed = (float)(time - updatedAt);
            Vector3 from = at, before = speed;
            bool first = updatedAt < 0;
            (at, speed, updatedAt) = (position, velocity, time);
            // There are no updates of a ball that lies still. The next one comes when something has knocked it away.
            if (before.magnitude < 0.5f) passed = Mathf.Min(passed, 0.02f);
            if (first || passed <= 0f || passed > 0.25f) return;

            // Drag changes the speed as well, and so does a stick that carries the ball along, but only little at a time.
            var jolt = velocity - before - Physics.gravity * passed;
            if (jolt.magnitude < Softest * Bounce + 40f * passed)
            {
                LetGo();
                return;
            }
            // It was put somewhere else.
            if ((position - from - (before + velocity) / 2f * passed).magnitude > 0.3f + jolt.magnitude * passed) return;

            // Where the way it came on and the way it goes on now cross is where it met what it knocked against.
            var turn = before - velocity;
            float met = Mathf.Clamp(Vector3.Dot(position - velocity * passed - from, turn) / turn.sqrMagnitude, 0f, passed);
            var place = from + before * met;
            if (!(Against(place, before + Physics.gravity * passed, jolt.normalized) is Surface surface)) return;
            if (surface != Surface.Stick)
            {
                // Two balls share it: each only gets half.
                Heard(surface, place, jolt.magnitude / Bounce * (surface == Surface.Ball ? 2f : 1f));
                return;
            }
            if (push == Vector3.zero) pushedSince = Time.unscaledTime;
            push += jolt;
            pushedAt = place;
        }

        private void LetGo()
        {
            if (push == Vector3.zero) return;
            float hard = push.magnitude / Bounce;
            push = Vector3.zero;
            Heard(Surface.Stick, pushedAt, hard);
        }

        /// <summary>What is next to the ball there, with it coming that fast and pushed that way.</summary>
        private Surface? Against(Vector3 place, Vector3 coming, Vector3 push)
        {
            // A ball that a stick lifts off the floor, or takes away from the wall, didn't come at them.
            bool Into(float speed, float side, float back) => speed * side > 0.5f && back * side < -0.5f;
            if (place.y - Radius < Arena.FloorY + 0.08f && Into(coming.y, -1f, push.y)) return Surface.Floor;
            float side = Mathf.Sign(place.x), end = Mathf.Sign(place.z);
            var corner = Arena.OnFloor(side * Court.HalfWidth, end * Court.HalfLength);
            if ((corner.x - place.x) * side < Radius + 0.1f && Into(coming.x, side, push.x)) return Surface.Wall;
            if ((corner.z - place.z) * end < Radius + 0.1f && Into(coming.z, end, push.z)) return Surface.Wall;

            if (Physics.CheckSphere(place, Radius + 0.1f, LayerMask.GetMask("Goal Post"), QueryTriggerInteraction.Ignore)) return Surface.Post;
            if (Physics.CheckSphere(place, Radius + 0.1f, LayerMask.GetMask("Goal Net"), QueryTriggerInteraction.Ignore)) return Surface.Net;

            // Of what moves, the nearest.
            Surface? nearest = null;
            float least = Reach;
            void Consider(Surface surface, float gap)
            {
                if (gap >= least) return;
                least = gap;
                nearest = surface;
            }
            foreach (var other in PuckRegistry.GetPucks())
                if (other && other != puck) Consider(Surface.Ball, Vector3.Distance(place, other.transform.position) - 2f * Radius);
            foreach (var player in PlayerRegistry.GetPlayers())
            {
                if (!player) continue;
                if (player.PlayerBody)
                {
                    var body = player.PlayerBody.transform;
                    Consider(Surface.Body, Apart(place, body.position, body.position + body.up * HeadHeight) - Radius - BodyRadius);
                }
                if (player.Stick && player.Stick.StickMesh)
                {
                    Consider(Surface.Stick, Apart(place, player.Stick.StickMesh.ShaftCollider) - Radius);
                    Consider(Surface.Stick, Apart(place, player.Stick.StickMesh.BladeCollider) - Radius);
                }
            }
            return nearest;
        }

        private static float Apart(Vector3 point, Vector3 from, Vector3 to)
        {
            var way = to - from;
            float along = way.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(point - from, way) / way.sqrMagnitude) : 0f;
            return Vector3.Distance(point, from + way * along);
        }

        private static float Apart(Vector3 point, Collider part)
        {
            if (!part || !part.enabled || !part.gameObject.activeInHierarchy) return float.PositiveInfinity;
            return Vector3.Distance(point, Physics.ClosestPoint(point, part, part.transform.position, part.transform.rotation));
        }

        /// <summary>The server says so too, or only it does: it knocked against something not long ago.</summary>
        private void Told(Surface? surface, float hard)
        {
            Note($"told by the game: {surface ?? Surface.Floor} {hard:F1} at {at:F1} ball {puck.NetworkObjectId}");
            if (Time.unscaledTime - heardAt < 0.25f || push != Vector3.zero || hard < Softest) return;
            Heard(surface ?? (at.y - Radius < Arena.FloorY + 0.4f ? Surface.Floor : Surface.Body), at, hard);
        }

        private void Heard(Surface surface, Vector3 place, float hard)
        {
            if (hard < Softest) return;
            // One knock can be in two updates, and somebody who only moves a ball about shouldn't rattle.
            if (surface == heard && Time.unscaledTime - heardAt < 0.1f && hard < heardHard * 1.3f) return;
            (heard, heardAt, heardHard) = (surface, Time.unscaledTime, hard);
            Note($"knock: {surface} {hard:F1} at {place:F1} ball {puck.NetworkObjectId}");
            play(surface, place, hard);
        }

        /// <summary>For tests, with -p:DefineConstants=KNOCKLOG.</summary>
        [System.Diagnostics.Conditional("KNOCKLOG")]
        public static void Note(string what) => Log.Info($"{what} frame {Time.frameCount} after {Time.unscaledDeltaTime * 1000f:F0} ms t={DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}");

        private void Play(Surface surface, Vector3 place, float hard)
        {
            float volume = Mathf.Pow(Mathf.Clamp01(hard / Hardest), 0.85f);
            switch (surface)
            {
                case Surface.Floor: Sounds.Play(hard < 3.5f ? "floor-soft" : hard < 9f ? "floor" : "floor-hard", place, volume); break;
                case Surface.Wall: Sounds.Play("wall", place, volume); break;
                case Surface.Stick: Sounds.Play("stick", place, volume); break;
                case Surface.Ball:
                    // Both balls come here, and that is one sound.
                    if (Time.unscaledTime - clashAt < 0.05f && Vector3.Distance(clash, place) < 1f) break;
                    (clash, clashAt) = (place, Time.unscaledTime);
                    Sounds.Play("ball", place, volume);
                    break;
                case Surface.Body: Sounds.Play("body", place, volume); break;
                case Surface.Net: Sounds.Play("body", place, volume * 0.5f); break;
                case Surface.Post:
                    Sounds.Play("ball", place, volume);
                    // It rings, but less than from a puck.
                    if (ring) Sounds.Play(ring, place, volume * 0.35f, 5f, 0.85f, 128);
                    break;
            }
        }

        [HarmonyPatch(typeof(SynchronizedObject), nameof(SynchronizedObject.Client_BufferSynchronizedObjectData))]
        private static class Updated
        {
            private static void Postfix(SynchronizedObject __instance, Vector3 position, Vector3 linearVelocity, double serverTime)
            {
                if (balls.Count == 0 || !balls.TryGetValue(__instance, out var ball)) return;
                try { ball.Moved(position, linearVelocity, serverTime); }
                catch (Exception e)
                {
                    // Everything else in this update still has to arrive.
                    Log.Error("no more sounds for this ball: " + e);
                    ball.Forget();
                }
            }
        }

        [HarmonyPatch(typeof(SynchronizedAudio), "Server_PlayRpc")]
        private static class GamesKnock
        {
            private static readonly FieldInfo Stage = AccessTools.Field(typeof(NetworkBehaviour), "__rpc_exec_stage");

            private static bool Prefix(SynchronizedAudio __instance, float volume)
            {
                if (games.Count == 0 || !games.TryGetValue(__instance, out var knock)) return true;
                // Whoever hosts a game comes through here twice, first to send it to the others.
                if (__instance.IsServer && Convert.ToInt32(Stage.GetValue(__instance)) != 1) return true;
                knock.Ball.Told(knock.Surface, volume * FullVolume);
                return false;
            }
        }
    }
}
