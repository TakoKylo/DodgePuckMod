using UnityEngine;

namespace Dodgeball
{
    /// <summary>Where on someone a ball landed, from the top.</summary>
    internal enum BodyPart : byte
    {
        Unknown,
        Head,
        Body,
        Legs,
    }

    /// <summary>What a ball came off on its way. The further down, the more there is to tell about it.</summary>
    internal enum Bounce : byte
    {
        None,
        Floor,
        Wall,
        Ball,
        Goal,
        Player,
    }

    /// <summary>
    /// Server: on every ball, what has happened to it since a stick last had it. The game says who a ball
    /// touched, but not where, nor what it came off before that.
    /// </summary>
    internal sealed class Flight : MonoBehaviour
    {
        // How hard it has to meet something, in m/s straight at it. Less is rolling along it.
        private const float Knock = 1.5f;

        private Bounce off;
        private Player offPlayer;

        /// <summary>The last player it hit, and what it had come off until then.</summary>
        public Player Struck { get; private set; }
        public BodyPart Part { get; private set; }
        public Bounce Off { get; private set; }
        public Player OffPlayer { get; private set; }

        private float struckAt = -1f;

        /// <summary>A stick has it now.</summary>
        public void Restart()
        {
            off = Bounce.None;
            offPlayer = null;
        }

        private void OnCollisionEnter(Collision collision)
        {
            var other = collision.gameObject;
            if (other.TryGetComponent<Stick>(out _)) return;
            if (other.TryGetComponent<PlayerBody>(out var body))
            {
                Strike(body.Player, PartOf(collision.collider));
                return;
            }
            if (collision.contactCount == 0 || Mathf.Abs(Vector3.Dot(collision.relativeVelocity, collision.GetContact(0).normal)) < Knock) return;
            var what = What(collision);
            if (what > off) off = what;
        }

        // Also while a stick has it, it bounces on the floor. What counts is from when it leaves.
        private void OnCollisionExit(Collision collision)
        {
            if (collision.gameObject.TryGetComponent<Stick>(out _)) Restart();
        }

        private void Strike(Player player, BodyPart part)
        {
            // Every collider of a body reports for itself. Of those it meets at once, the highest counts.
            if (player == Struck && Time.fixedTime == struckAt)
            {
                if (part < Part) Part = part;
                return;
            }
            Struck = player;
            struckAt = Time.fixedTime;
            Part = part;
            Off = off;
            OffPlayer = offPlayer;
            off = Bounce.Player;
            offPlayer = player;
        }

        private static BodyPart PartOf(Collider collider)
        {
            if (collider.GetComponentInParent<PlayerHead>()) return BodyPart.Head;
            return collider.name == BallBody.LegsName || collider.GetComponentInParent<PlayerLegPad>() ? BodyPart.Legs : BodyPart.Body;
        }

        private static Bounce What(Collision collision)
        {
            if (collision.gameObject.TryGetComponent<Puck>(out _)) return Bounce.Ball;
            switch (LayerMask.LayerToName(collision.collider.gameObject.layer))
            {
                case "Ice": return Bounce.Floor;
                case "Boards": return Bounce.Wall;
                case "Goal Post":
                case "Goal Frame":
                case "Goal Net": return Bounce.Goal;
                default: return Bounce.None;
            }
        }
    }
}
