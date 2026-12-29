using System.Collections.Generic;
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

    /// <summary>
    /// What a ball came off before it hit someone. That can only be another player. The rest is what a
    /// server older than 2.1.1 sends, where a ball still counted after it had bounced.
    /// </summary>
    internal enum Bounce : byte
    {
        None,
        Floor,
        Wall,
        Ball,
        Goal,
        Player,
    }

    /// <summary>A ball coming to somebody's body.</summary>
    internal struct Touch
    {
        public Player Player;
        public BodyPart Part;
        public Vector3 Velocity;
        public Vector3 Where;
    }

    /// <summary>
    /// Server: on every ball, whose shot it is and whom it hits. Only a ball that is still in the air puts
    /// someone out. It is live from when a stick has it until it touches the floor, a wall, a goal or
    /// another ball. Then it is dead until a stick has it again. A ball that is pushed along the floor hops
    /// a little all the way, and that isn't the air yet. Players don't end a shot: it still counts when it
    /// comes off somebody, and getting a stick on it saves nobody.
    ///
    /// The game only says that a ball touched someone, and also says so when it was merely about to. So
    /// this goes by the collisions themselves.
    /// </summary>
    internal sealed class Flight : MonoBehaviour
    {
        // Most shots start on the floor, and the stick may press the ball onto it. From lower than this, in
        // metres, touching it is part of the shot, but only as long as the stick is there as well.
        private const float LowShot = 0.15f, Release = 0.005f;

        // To count it has to have been this high off the floor, in metres. Of the shots along the floor with a
        // real stick (t33) most never get over 3 cm, and those that do fly are soon much higher.
        public const float Lift = 0.1f;

        // Whoever has it on their stick for this long has caught it, and that does end the shots of others.
        private const float Caught = 0.2f;

        // Things that press on each other let go for a moment now and then. Up to this long is still one touch.
        private const float PlayerGap = 0.1f, WallGap = 0.02f;

        // When it gets to somebody and to the floor this close together, in seconds, it has bounced.
        private const float PhotoFinish = 0.002f;

        // The wall is everything of the court but the floor. If two happen at once, they count in this order.
        private enum Thing { Stick, Floor, Wall, Body }

        private struct Contact
        {
            public Thing Thing;
            public Player Player;
            public BodyPart Part;
            public float When;      // in seconds, from the start of the physics step it is reported in
        }

        private struct Hold
        {
            public float Since;
            public float Until;
            // Of the ball when the stick let go.
            public float Speed;
            public bool Low;
        }

        private readonly List<Contact> contacts = new List<Contact>();      // in this step

        // Since it was last dead, whose sticks had it. And when it last touched whose body, the floor and a wall.
        private readonly Dictionary<Player, Hold> holds = new Dictionary<Player, Hold>();
        private readonly Dictionary<Player, float> bodies = new Dictionary<Player, float>();
        private readonly List<Player> ended = new List<Player>();
        private float floorAt = -1f, wallAt = -1f;

        // How high it has been since it was last on the floor, up to the end of the last step: whoever it hits in this
        // one may kick it up.
        private float rise;

        private Puck puck;
        private int floorLayer;

        /// <summary>How high its middle is when it lies on the floor.</summary>
        public float LyingAt { get; set; }

        private float Height => transform.position.y - LyingAt;

        /// <summary>Whether it is in the air and comes from a stick.</summary>
        private bool IsShot => holds.Count > 0 && wallAt != Time.fixedTime && floorAt != Time.fixedTime && rise >= Lift;

        private void Awake()
        {
            puck = GetComponent<Puck>();
            floorLayer = LayerMask.NameToLayer("Ice");
        }

        /// <summary>A throw that is made up, for bots and tests: as if it just left this player's stick.</summary>
        public static void Throw(Puck puck, Player player, Vector3 velocity)
        {
            EventManager.Trigger(new PuckTouched(puck, player, true));
            if (puck.TryGetComponent<Flight>(out var flight)) flight.contacts.Add(new Contact { Thing = Thing.Stick, Player = player, When = -1f });
            puck.Rigidbody.linearVelocity = velocity;
        }

        /// <summary>After every physics step: goes through what it touched, in the order that happened.</summary>
        public void Step(DodgeballGameMode mode)
        {
            float now = Time.fixedTime;
            if (contacts.Count > 1) contacts.Sort((a, b) => a.When != b.When ? a.When.CompareTo(b.When) : a.Thing.CompareTo(b.Thing));
            foreach (var contact in contacts)
            {
                switch (contact.Thing)
                {
                    case Thing.Stick:
                        if (contact.Player && !mode.IsOut(contact.Player)) Held(contact.Player, now);
                        break;
                    case Thing.Floor:
                    case Thing.Wall:
                        Bounced(contact.Thing, now);
                        break;
                    case Thing.Body:
                        bool came = !bodies.TryGetValue(contact.Player, out float at) || now - at > PlayerGap;
                        bodies[contact.Player] = now;
                        if (came) mode.JudgeTouch(puck, this, new Touch
                        {
                            Player = contact.Player, Part = PartOf(contact.Player),
                            Velocity = puck.VelocityBeforeCollisions, Where = transform.position,
                        });
                        break;
                }
            }
            contacts.Clear();
            rise = floorAt == now ? 0f : Mathf.Max(rise, Height);
            // Once it has gone to sleep nothing is reported any more, but it still lies against that wall.
            if (now - wallAt <= WallGap && puck.Rigidbody.IsSleeping()) wallAt = now;
        }

        private void Held(Player player, float now)
        {
            if (!holds.TryGetValue(player, out var hold) || now - hold.Until > PlayerGap) hold.Since = now;
            hold.Until = now;
            hold.Speed = puck.Rigidbody.linearVelocity.magnitude;
            hold.Low = Height < LowShot;
            if (now - hold.Since >= Caught) holds.Clear();
            holds[player] = hold;
        }

        private void Bounced(Thing off, float now)
        {
            // It can lie against a wall when somebody shoots it. Coming to one is a bounce.
            bool came = off == Thing.Wall && now - wallAt > WallGap;
            foreach (var hold in holds)
                if (came || (off == Thing.Floor && !hold.Value.Low) || now - hold.Value.Until > Release) ended.Add(hold.Key);
            foreach (var player in ended) holds.Remove(player);
            ended.Clear();
            if (off == Thing.Floor) floorAt = now;
            else wallAt = now;
        }

        /// <summary>Whether it still is somebody's shot, in the air or only just leaving the stick.</summary>
        public bool IsSomebodys => holds.Count > 0;

        /// <summary>Whether it could put someone out right now.</summary>
        public bool IsLive(float minimumSpeed)
        {
            if (!IsShot) return false;
            if (puck.Rigidbody.linearVelocity.magnitude >= minimumSpeed) return true;
            foreach (var hold in holds)
                if (hold.Value.Speed >= minimumSpeed) return true;
            return false;
        }

        /// <summary>
        /// Whose shot puts the player out that it touches now, or null if it is harmless. It has to be fast
        /// enough at this moment, or have been when it was shot: most people hold their stick in front of
        /// them, and that slows it down but must not save them.
        /// </summary>
        public Player ShooterAt(Touch touch, float minimumSpeed, bool friendlyFire)
        {
            if (!IsShot) return null;
            var target = touch.Player;
            bool fast = touch.Velocity.magnitude >= minimumSpeed;
            Player shooter = null;
            float latest = -1f;
            foreach (var hold in holds)
            {
                var player = hold.Key;
                if (!player || player == target || (player.Team == target.Team && !friendlyFire)) continue;
                if (hold.Value.Until <= latest || (!fast && hold.Value.Speed < minimumSpeed)) continue;
                shooter = player;
                latest = hold.Value.Until;
            }
            return shooter;
        }

        /// <summary>The last other player it came off, body or stick, on its way from the shooter to this one.</summary>
        public Player Between(Player shooter, Player target)
        {
            Player last = null;
            float latest = holds.TryGetValue(shooter, out var shot) ? shot.Until : -1f;
            void Consider(Player player, float at)
            {
                if (!player || player == shooter || player == target || at <= latest) return;
                last = player;
                latest = at;
            }
            foreach (var body in bodies) Consider(body.Key, body.Value);
            foreach (var hold in holds) Consider(hold.Key, hold.Value.Until);
            return last;
        }

        /// <summary>Every collider of a body reports for itself. Of those it meets at once, the highest counts.</summary>
        private BodyPart PartOf(Player player)
        {
            var part = BodyPart.Legs;
            foreach (var contact in contacts)
                if (contact.Thing == Thing.Body && contact.Player == player && contact.Part < part) part = contact.Part;
            return part;
        }

        private void OnCollisionEnter(Collision collision) => Note(collision);
        private void OnCollisionStay(Collision collision) => Note(collision);

        private void Note(Collision collision)
        {
            if (!Reaches(collision, out float when)) return;
            var contact = new Contact { When = when };
            if (collision.gameObject.TryGetComponent<PlayerBody>(out var body))
            {
                if (!body.Player) return;
                contact.Thing = Thing.Body;
                contact.Player = body.Player;
                contact.Part = PartOf(collision.collider);
            }
            else if (collision.gameObject.TryGetComponent<Stick>(out var stick))
            {
                contact.Thing = Thing.Stick;
                contact.Player = stick.Player;
            }
            else
            {
                contact.Thing = collision.collider.gameObject.layer == floorLayer ? Thing.Floor : Thing.Wall;
                contact.When -= PhotoFinish;
            }
            contacts.Add(contact);
        }

        /// <summary>
        /// Whether they really meet in this step, and when. While a ball is at a stick the game has the
        /// physics look a step ahead, and then Unity also reports what the ball is about to reach, or to
        /// pass: but only what it does come up against pushes back.
        /// </summary>
        internal static bool Reaches(Collision collision, out float when)
        {
            bool pushes = collision.impulse.sqrMagnitude > 1e-8f;
            float gap = float.MaxValue;
            var normal = Vector3.zero;
            for (int i = 0; i < collision.contactCount; i++)
            {
                var point = collision.GetContact(i);
                if (point.separation >= gap) continue;
                gap = point.separation;
                normal = point.normal;
            }
            when = 0f;
            if (collision.contactCount == 0) return pushes;
            if (!pushes && gap > 0.002f) return false;
            // Apart at the start of the step, they meet later in it. If they overlap already, they met before.
            when = gap / Mathf.Max(0.05f, Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal)));
            return true;
        }

        private static BodyPart PartOf(Collider collider)
        {
            if (collider.GetComponentInParent<PlayerHead>()) return BodyPart.Head;
            return collider.name == BallBody.LegsName || collider.GetComponentInParent<PlayerLegPad>() ? BodyPart.Legs : BodyPart.Body;
        }
    }
}
