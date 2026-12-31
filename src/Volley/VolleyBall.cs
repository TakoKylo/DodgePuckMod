using System.Collections.Generic;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Server: on every volleyball, what it touches. What that means is up to the mode. As in dodgeball it goes by the
    /// collisions themselves: the game also says that a stick has the ball when that is merely about to happen.
    /// </summary>
    internal sealed class VolleyBall : MonoBehaviour
    {
        // If two happen at once they count in this order: whoever just gets a stick under the ball has saved it.
        private enum Thing { Stick, Body, Net, Wall, Floor }

        private struct Contact
        {
            public Thing Thing;
            public Player Player;
            public Wall Wall;
            public Vector3 Push;        // the way the ball is pushed by it, of length 1
            public Vector3 Swing;       // how fast the stick moves where it has the ball
            public float When;          // in seconds, from the start of the physics step it is reported in
        }

        // A stick can lose the ball for a moment and have it again. Within this many seconds that is one touch.
        private const double OneTouch = 0.3, OneKnock = 0.05;

        // Once the others have had it, whoever had it before them can have it anew after this many seconds.
        private const double Since = 0.1;

        // A swing goes on through the ball and has it several times over. What counts is the hardest it was hit in this
        // many seconds, and only if that is clearly harder than what it already goes by.
        private const double OneSwing = 0.15;
        private const float Harder = 1.1f;

        // A stick that comes from above presses a low ball onto the floor before it goes up. This soon after it was hit
        // that is part of the hit.
        private const double OffFloor = 0.1;

        // What the net gives back of a ball's speed, and its tape. The rest of the way it only brushes along.
        private const float OffNet = 0.1f, OffTape = 0.45f, AlongNet = 0.85f;

        private readonly List<Contact> contacts = new List<Contact>();      // in this step
        private readonly Dictionary<Player, double> sticks = new Dictionary<Player, double>();
        private readonly Dictionary<Wall, double> walls = new Dictionary<Wall, double>();
        private double netAt = -1;
        private int floorLayer;

        // How it goes on after a stick had it, as long as nothing else gets in its way. That needs seeing to: the game slows
        // down a puck that leaves a stick upwards, by a little for every part of the stick that lets go of it.
        private BallPath sent;
        private bool free;
        private double stickAt;

        // Whose hit that was, when it began, how hard it was, and whether the ball was below the net's top then.
        private Player hitter;
        private double hitAt;
        private float hardest;

        /// <summary>The ball was below the net's top when this touch began. It stays that kind of hit to the end.</summary>
        public bool Low { get; private set; }

        /// <summary>For the test server: every time a stick has a ball, how it would have flown off and what pushed it.</summary>
        internal static System.Action<VolleyBall, Player, BallPath, Vector3, Vector3> Watched;

        public Puck Puck { get; private set; }

        /// <summary>Where it is and how it flies, as the court has it.</summary>
        public BallPath Path
        {
            get => new BallPath(Arena.ToCourt(Puck.Rigidbody.position), Arena.WayOnCourt(Puck.Rigidbody.linearVelocity));
            set => Puck.Rigidbody.linearVelocity = Arena.WayInWorld(value.Speed);
        }

        private void Awake()
        {
            Puck = GetComponent<Puck>();
            floorLayer = LayerMask.NameToLayer("Ice");
        }

        /// <summary>After every physics step: goes through what it touched, in the order that happened.</summary>
        public void Step(VolleyballGameMode mode, float deltaTime)
        {
            if (free && Time.fixedTimeAsDouble - stickAt > OneTouch) free = false;
            if (free) sent.Go(mode.Field, deltaTime);
            if (free && contacts.Count == 0) Path = sent;
            if (contacts.Count > 1) contacts.Sort((a, b) => a.Thing == b.Thing ? a.When.CompareTo(b.When) : a.Thing.CompareTo(b.Thing));
            // Whoever serves may stand or lie on it. It gets away from there all the same.
            bool saved = false, onFloor = false, blocked = false, served = mode.GetsServed(this);
            foreach (var contact in contacts)
                if (contact.Thing == Thing.Floor) onFloor = true;
                else if (contact.Thing != Thing.Stick && !(served && contact.Thing == Thing.Body)) blocked = true;
            if (blocked || onFloor && !GoesUp && !served) free = false;
            bool alone = !blocked && (!onFloor || free);
            foreach (var contact in contacts)
                switch (contact.Thing)
                {
                    case Thing.Stick:
                        var raw = Path;
                        saved |= Strike(mode, contact, alone, !blocked);
                        Watched?.Invoke(this, contact.Player, raw, contact.Push, contact.Swing);
                        break;
                    case Thing.Body:
                        if (served) PassThrough(!blocked);
                        else mode.OffBody(this, contact.Player);
                        break;
                    case Thing.Wall:
                        if (!walls.TryGetValue(contact.Wall, out double at) || Time.fixedTimeAsDouble - at > OneKnock) mode.OffWall(this, contact.Wall);
                        walls[contact.Wall] = Time.fixedTimeAsDouble;
                        break;
                    case Thing.Net:
                        if (Time.fixedTimeAsDouble - netAt > OneKnock) IntoNet(contact.Push);
                        netAt = Time.fixedTimeAsDouble;
                        break;
                    case Thing.Floor:
                        if (GoesUp || served && free) PassThrough(true);
                        else if (!saved) mode.Landed(this);
                        break;
                }
            contacts.Clear();
        }

        /// <summary>A stick has just sent it up, and nothing but the floor is in its way.</summary>
        private bool GoesUp => free && sent.Speed.y > 0f && Time.fixedTimeAsDouble - hitAt < OffFloor;

        /// <summary>A stick has it. True if that keeps it off the floor.</summary>
        /// <param name="alone">There is nothing else that it has to come off in this step.</param>
        /// <param name="open">At most the floor.</param>
        private bool Strike(VolleyballGameMode mode, in Contact contact, bool alone, bool open)
        {
            if (!mode.Reaches(this, contact.Player))
            {
                PassThrough(alone);
                return false;
            }
            double now = Time.fixedTimeAsDouble;
            float hard = Puck.Rigidbody.linearVelocity.magnitude;
            bool isNew = Touch(contact.Player);
            if (isNew) (hitter, hitAt, hardest, Low) = (contact.Player, now, 0f, Path.At.y < mode.Field.NetHeight);
            // The rest of a swing, or one that comes back. It has been hit already, and leaves the way it was.
            else if (contact.Player != hitter || now - hitAt > OneSwing || hard < hardest * Harder)
            {
                PassThrough(alone);
                return Puck.Rigidbody.linearVelocity.y > 0f;
            }
            hardest = hard;
            if (!mode.Struck(this, contact.Player, contact.Push, contact.Swing, isNew)) return false;
            sent = Path;
            free = open && (alone || sent.Speed.y > 0f);
            return true;
        }

        /// <summary>It goes on as if that stick wasn't there.</summary>
        /// <param name="alone">There is nothing else that it has to come off in this step.</param>
        private void PassThrough(bool alone)
        {
            if (!alone) return;
            if (free)
            {
                // The stick has pushed it along a little, too.
                Puck.Rigidbody.position = Arena.ToWorld(sent.At);
                Path = sent;
            }
            else Puck.Rigidbody.linearVelocity = Puck.VelocityBeforeCollisions;
        }

        /// <summary>Whether this player's stick has it, or had it a moment ago.</summary>
        public bool IsOn(Player player) => sticks.TryGetValue(player, out double at) && Time.fixedTimeAsDouble - at <= OneTouch;

        /// <summary>Notes that this player's stick has it. True if that is a new touch.</summary>
        public bool Touch(Player player)
        {
            double now = Time.fixedTimeAsDouble;
            bool isNew = !sticks.TryGetValue(player, out double at) || now - at > OneTouch;
            sticks[player] = stickAt = now;
            if (!isNew) return false;
            Lose();
            foreach (var one in new List<Player>(sticks.Keys))
                if (!one || one.Team != player.Team && now - sticks[one] > Since) sticks.Remove(one);
            return true;
        }

        /// <summary>It doesn't fly the way the last stick sent it any more.</summary>
        public void Lose() => free = false;

        /// <summary>A net gives way, where the ball itself would bounce off anything.</summary>
        private void IntoNet(Vector3 push)
        {
            float came = -Vector3.Dot(Puck.VelocityBeforeCollisions, push);
            if (came <= 0f) return;
            var body = Puck.Rigidbody;
            var along = Vector3.ProjectOnPlane(body.linearVelocity, push);
            body.linearVelocity = along * AlongNet + push * (came * (push.y > 0.3f ? OffTape : OffNet));
        }

        private void OnCollisionEnter(Collision collision) => Note(collision);
        private void OnCollisionStay(Collision collision) => Note(collision);

        private void Note(Collision collision)
        {
            if (!Flight.Reaches(collision, out float when)) return;
            var contact = new Contact { When = when };
            if (collision.gameObject.TryGetComponent<Stick>(out var stick))
            {
                if (!stick.Player) return;
                contact.Thing = Thing.Stick;
                contact.Player = stick.Player;
                if (stick.Rigidbody && collision.contactCount > 0) contact.Swing = Arena.WayOnCourt(stick.Rigidbody.GetPointVelocity(collision.GetContact(0).point));
            }
            else if (collision.gameObject.TryGetComponent<PlayerBody>(out var body))
            {
                if (!body.Player) return;
                contact.Thing = Thing.Body;
                contact.Player = body.Player;
            }
            else if (Cage.IsNet(collision.gameObject)) contact.Thing = Thing.Net;
            else if (collision.collider.gameObject.layer == floorLayer) contact.Thing = Thing.Floor;
            else contact.Thing = Thing.Wall;
            for (int i = 0; i < collision.contactCount; i++) contact.Push += collision.GetContact(i).normal;
            contact.Push = contact.Push.normalized;
            if (contact.Thing == Thing.Wall && (contact.Wall = Cage.WallOf(collision.gameObject, Arena.WayOnCourt(contact.Push))) == Wall.None) return;
            contacts.Add(contact);
        }
    }
}
