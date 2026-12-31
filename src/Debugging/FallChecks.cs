using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// For the test server: of everybody who is tipped over, step by step how they stood, and what their body
    /// and their stick touched, from a little before until a little after it.
    /// </summary>
    internal static class FallChecks
    {
        private const float Tipped = 0.9f;                      // about 26 degrees
        private const int StepsBefore = 60, StepsAfter = 40;
        private static readonly Dictionary<PlayerBody, Story> stories = new Dictionary<PlayerBody, Story>();
        private static bool watching;
        private static int falls;

        private sealed class Story
        {
            public readonly Queue<string> Before = new Queue<string>();
            public int Steps, Left;
            public bool Down;
        }

        /// <summary>On a body or a stick: what touched it in this step.</summary>
        private sealed class Noted : MonoBehaviour
        {
            private readonly List<string> touched = new List<string>();

            public string Take()
            {
                string all = touched.Count == 0 ? "-" : string.Join(" + ", touched.Distinct());
                touched.Clear();
                return all;
            }

            private void OnCollisionEnter(Collision collision) => Note(collision);
            private void OnCollisionStay(Collision collision) => Note(collision);

            private void Note(Collision collision)
            {
                if (!watching) return;
                float deep = 0f;
                for (int i = 0; i < collision.contactCount; i++) deep = Mathf.Min(deep, collision.GetContact(i).separation);
                var other = collision.collider;
                string whose = other.GetComponentInParent<PlayerBody>() is PlayerBody body ? $" of body {body.NetworkObjectId}" : other.GetComponentInParent<Stick>() is Stick stick ? $" of stick {stick.NetworkObjectId}" : "";
                touched.Add($"{other.name}{whose} ({LayerMask.LayerToName(other.gameObject.layer)}, push {collision.impulse:F1}, {-deep * 100f:F0} cm in)");
            }
        }

        public static void Watch()
        {
            Stop();
            watching = true;
            PhysicsManager.OnBeforeSimulate += Look;
            PhysicsManager.OnAfterSimulate += Step;
            falls = 0;
            Look();
        }

        public static void Stop()
        {
            watching = false;
            PhysicsManager.OnBeforeSimulate -= Look;
            PhysicsManager.OnAfterSimulate -= Step;
            stories.Clear();
        }

        /// <summary>Before a step, so that what a new body touches in its first one is seen as well.</summary>
        public static void Look(float deltaTime = 0f)
        {
            if (!watching) return;
            foreach (var player in PlayerRegistry.GetPlayers())
            {
                var body = player.PlayerBody;
                if (!body) continue;
                if (!stories.ContainsKey(body)) stories[body] = new Story();
                if (!body.GetComponent<Noted>()) body.gameObject.AddComponent<Noted>();
                if (player.Stick && !player.Stick.GetComponent<Noted>()) player.Stick.gameObject.AddComponent<Noted>();
            }
            foreach (var gone in stories.Keys.Where(body => !body).ToList()) stories.Remove(gone);
        }

        private static void Step(float deltaTime)
        {
            foreach (var player in PlayerRegistry.GetPlayers())
            {
                var body = player.PlayerBody;
                if (!body || !stories.TryGetValue(body, out var story)) continue;
                story.Steps++;
                string line = Say(player, body, story.Steps);
                bool tipped = body.Upwardness < Tipped;
                if (tipped && !story.Down)
                {
                    Log.Info($"fall {++falls}: {player.Team}:{player.OwnerClientId} (body {body.NetworkObjectId}, stick {(player.Stick ? player.Stick.NetworkObjectId : 0)}) at {Arena.ToCourt(body.transform.position):F2}, {story.Steps} steps after they were put there, {Managers.Game.Phase} {Managers.Game.Tick}");
                    foreach (string before in story.Before) Log.Info($"fall {falls} {before}");
                    story.Before.Clear();
                    story.Left = StepsAfter;
                }
                if (story.Down && !tipped) Log.Info($"stood up again: {player.Team}:{player.OwnerClientId}, {story.Steps} steps after they were put there");
                story.Down = tipped;
                if (story.Left > 0)
                {
                    story.Left--;
                    Log.Info($"fall {falls} {line}");
                    continue;
                }
                story.Before.Enqueue(line);
                if (story.Before.Count > StepsBefore) story.Before.Dequeue();
            }
        }

        private static string Say(Player player, PlayerBody body, int step)
        {
            var up = body.transform.InverseTransformDirection(Vector3.up);      // to the player's left if x is above 0, back if z is
            var stick = player.Stick;
            return $"step {step}: up={body.Upwardness:F2} leans=({-up.x:F2}, {-up.z:F2}) at={body.Rigidbody.position:F2} v={body.Rigidbody.linearVelocity:F1} turns={body.Rigidbody.angularVelocity:F1} balance={body.KeepUpright.Balance:F2} "
                + $"{(body.HasSlipped ? "slipping " : "")}{(body.HasFallen ? "fallen " : "")}{(body.IsFrozen ? "held " : "")}body: {Taken(body)}"
                + (stick ? $" | stick turns={stick.Rigidbody.angularVelocity:F1} v={stick.Rigidbody.linearVelocity:F1} blade={stick.BladeHandlePosition:F2} wants={(player.StickPositioner ? player.StickPositioner.BladeTargetPosition : Vector3.zero):F2}: {Taken(stick)}" : " | no stick");
        }

        private static string Taken(Component on) => on.TryGetComponent<Noted>(out var noted) ? noted.Take() : "not noted";
    }
}
