using UnityEngine;
using UnityEngine.Rendering;

namespace Dodgeball
{
    /// <summary>Makes a puck look and sound like a dodgeball. It has a trail for as long as it can put someone out.</summary>
    internal sealed class BallView : MonoBehaviour
    {
        private const string PuckMesh = "puck", OtherBall = "BallMesh";

        private Puck puck;
        private Renderer original;
        private GameObject ball;
        private Renderer[] parts;
        private TrailRenderer trail;     // on its own object, as it would be outlined with the ball
        private Knocks knocks;

        public static void Dress(Puck puck)
        {
            if (puck && !puck.GetComponent<BallView>()) puck.gameObject.AddComponent<BallView>();
        }

        public static void UndressAll()
        {
            foreach (var puck in PuckRegistry.GetPucks())
                if (puck && puck.TryGetComponent<BallView>(out var view)) Destroy(view);
        }

        private void Awake()
        {
            puck = GetComponent<Puck>();
            var mine = transform.Find(PuckMesh);
            if (mine) mine.TryGetComponent(out original);

            float radius = Wire.State.Court.BallRadius;
            // The puck's own layer, which is what the outline and silhouette options look for.
            ball = Ball.Make(transform, radius, original ? original.gameObject.layer : gameObject.layer, puck.NetworkObjectId);
            parts = ball.GetComponentsInChildren<Renderer>();
            StayBall();

            trail = new GameObject("Dodgeball Trail").AddComponent<TrailRenderer>();
            trail.transform.SetParent(transform, false);
            trail.sharedMaterial = Look.Clear;
            trail.time = 0.22f;
            trail.startWidth = radius * 1.5f;
            trail.endWidth = 0f;
            trail.minVertexDistance = 0.1f;
            trail.startColor = new Color(1f, 0.93f, 0.8f, 0.5f);
            trail.endColor = new Color(1f, 0.93f, 0.8f, 0f);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.emitting = false;

            knocks = Knocks.Of(puck);
        }

        private void Update()
        {
            trail.emitting = Wire.IsLive(puck);
            knocks?.Tick();
        }

        // Whoever hosts the game gets no updates of it: there it is the ball itself.
        private void FixedUpdate()
        {
            if (knocks != null && puck.IsServer) knocks.Moved(puck.Rigidbody.position, puck.Rigidbody.linearVelocity, Time.fixedTimeAsDouble);
        }

        // Late, so that it comes after what other mods did in this frame.
        private void LateUpdate() => StayBall();

        /// <summary>
        /// The puck sits inside the ball, where the game's silhouette option would show it through the ball.
        /// Baseball makes balls out of pucks as well, and shows every puck again when it stops, which is a
        /// frame after dodgeball started. It does that with forceRenderingOff, so this is the other switch.
        /// Competitive Adjustments gives pucks another size, or has them be balls of its own, and hides the rest.
        /// </summary>
        private void StayBall()
        {
            if (original && original.enabled) original.enabled = false;
            if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
            foreach (var part in parts)
                if (!part.enabled) part.enabled = true;
            var other = transform.Find(OtherBall);
            if (other && other.TryGetComponent<Renderer>(out var its) && its.enabled) its.enabled = false;
        }

        private void OnDestroy()
        {
            knocks?.Forget();
            if (original) original.enabled = true;
            if (ball) Destroy(ball);
            if (trail) Destroy(trail.gameObject);
        }
    }
}
