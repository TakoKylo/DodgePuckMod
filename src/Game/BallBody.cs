using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Server: turns pucks into balls you can be hit by. The ball is still the game's puck, so sticks,
    /// goals and network sync work as they always do; only its shape and bounce change. Clients follow
    /// the server's position and need none of this.
    /// </summary>
    internal static class BallBody
    {
        private const string ColliderName = "Dodgeball Collider";
        public const string LegsName = "Dodgeball Legs";

        private const float SmallestHop = 0.7f;     // m/s, a hop of 2.5 cm

        private static PhysicsMaterial rubber;

        /// <summary>Gives it the shape and the bounce. False if it has them already.</summary>
        /// <param name="toSticks">How much larger it is for sticks than for everything else, in metres.</param>
        public static bool Shape(Puck puck, float radius, float bounciness, float toSticks = 0f)
        {
            if (puck.transform.Find(ColliderName)) return false;
            puck.StickCollider.enabled = false;
            puck.IceCollider.enabled = false;

            if (!rubber) rubber = new PhysicsMaterial("Dodgeball") { dynamicFriction = 0.3f, staticFriction = 0.3f, bounceCombine = PhysicsMaterialCombine.Maximum };
            rubber.bounciness = bounciness;

            // Competitive Adjustments can have skaters let pucks through. With more to say than they have, a ball still hits them.
            var sphere = Sphere(puck, ColliderName, radius);
            sphere.includeLayers = LayerMask.GetMask("Player Mesh");
            if (toSticks <= 0f) return true;
            var sticks = LayerMask.GetMask("Stick");
            sphere.excludeLayers = sticks;
            Sphere(puck, ColliderName + " for Sticks", radius + toSticks).excludeLayers = ~sticks;
            return true;
        }

        private static SphereCollider Sphere(Puck puck, string name, float radius)
        {
            var shape = new GameObject(name) { layer = puck.StickCollider.gameObject.layer };
            shape.transform.SetParent(puck.transform, false);
            var sphere = shape.AddComponent<SphereCollider>();
            sphere.radius = radius;
            sphere.sharedMaterial = rubber;
            sphere.layerOverridePriority = 1;
            return sphere;
        }

        /// <summary>
        /// Ends a ball's last small hops. With this much bounce, and the game letting even the slowest
        /// touch of the floor bounce, they would go on for ever and a ball lying there trembles.
        /// </summary>
        public static void Settle(Puck puck, float radius)
        {
            var body = puck.Rigidbody;
            float lying = Arena.FloorY + radius, above = body.position.y - lying;
            if (puck.HasStickContact || above > 0.03f) return;
            var velocity = body.linearVelocity;
            if (Mathf.Abs(velocity.y) > SmallestHop) return;
            if (velocity.y > 0f) body.linearVelocity = new Vector3(velocity.x, 0f, velocity.z);
            // Down onto the floor, or it falls these last millimetres and bounces from that.
            if (above > 0.0005f && above < 0.006f) body.position = new Vector3(body.position.x, lying, body.position.z);
        }

        /// <summary>
        /// Skaters have no collider below about half a metre, which a puck slides under and so would a
        /// ball. This gives them legs that only balls can touch.
        /// </summary>
        public static void AddLegs(PlayerBody body)
        {
            if (body.transform.Find(LegsName) || !body.TryGetComponent<CapsuleCollider>(out var torso)) return;
            var rigidbody = body.Rigidbody;
            var inertia = rigidbody.inertiaTensor;
            var inertiaRotation = rigidbody.inertiaTensorRotation;
            var centerOfMass = rigidbody.centerOfMass;

            var legs = new GameObject(LegsName) { layer = LayerMask.NameToLayer("Player Mesh") };
            legs.transform.SetParent(body.transform, false);
            var capsule = legs.AddComponent<CapsuleCollider>();
            capsule.excludeLayers = ~LayerMask.GetMask("Puck");
            capsule.radius = torso.radius * 0.8f;
            // From just off the floor (the body's origin is at the skates) to a little way up inside the torso.
            float bottom = 0.05f, top = torso.center.y - torso.height / 2f + torso.radius;
            capsule.height = top - bottom;
            capsule.center = new Vector3(torso.center.x, (top + bottom) / 2f, torso.center.z);

            // A new collider makes Unity work these out again, which would change how they skate.
            rigidbody.inertiaTensor = inertia;
            rigidbody.inertiaTensorRotation = inertiaRotation;
            rigidbody.centerOfMass = centerOfMass;
        }

        public static void RemoveLegs(PlayerBody body)
        {
            var legs = body ? body.transform.Find(LegsName) : null;
            if (legs) Object.Destroy(legs.gameObject);
        }
    }
}
