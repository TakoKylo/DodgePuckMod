using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dodgeball
{
    /// <summary>
    /// Makes a puck look and sound like a ball. A dodgeball has a trail for as long as it can put someone out, and a
    /// volleyball when it is fast. That one also shows where it will come down.
    /// </summary>
    internal sealed class BallView : MonoBehaviour
    {
        private const string PuckMesh = "puck", OtherBall = "BallMesh";
        private const float FastFrom = 13f;     // m/s

        private Puck puck;
        private Renderer original;
        private GameObject ball;
        private Renderer[] parts;
        private TrailRenderer trail;     // on its own object, as it would be outlined with the ball
        private Knocks knocks;
        private Landing landing;

        public static void Dress(Puck puck)
        {
            if (puck && !puck.GetComponent<BallView>()) puck.gameObject.AddComponent<BallView>();
        }

        public static void UndressAll()
        {
            foreach (var puck in PuckRegistry.GetPucks())
                if (puck && puck.TryGetComponent<BallView>(out var view)) DestroyImmediate(view);     // it can get another one at once
        }

        /// <summary>The skin of this game's balls has only come in now.</summary>
        public static void Repaint()
        {
            foreach (var puck in PuckRegistry.GetPucks())
                if (puck && puck.TryGetComponent<BallView>(out var view)) Ball.Paint(view.ball, puck.NetworkObjectId);
        }

        private void Awake()
        {
            puck = GetComponent<Puck>();
            var mine = transform.Find(PuckMesh);
            if (mine) mine.TryGetComponent(out original);

            float radius = Playing.BallRadius;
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
            if (Playing.Volleyball) landing = new Landing(puck);
        }

        private void Update()
        {
            trail.emitting = Playing.Volleyball ? SpeedOf(puck).magnitude > FastFrom : Wire.IsLive(puck);
            knocks?.Tick();
            landing?.Tick();
        }

        /// <summary>
        /// Where the ball is and how it moves, by the last the server said. Whoever hosts the game has the ball itself.
        /// On the screen it is a little further on, and the speed the game gives for that is no use: it goes down to a
        /// third the further the game has to guess.
        /// </summary>
        public static Vector3 SpeedOf(Puck puck, out Vector3 at)
        {
            at = puck.transform.position;
            if (puck.IsServer) return puck.Rigidbody.linearVelocity;
            var from = Interpolator?.Invoke(puck.SynchronizedObject);
            if (Samples == null || from == null || !from.HasSamples) return puck.SynchronizedObject.PredictedLinearVelocity;
            var newest = Samples(from).Newest;
            at = newest.Position;
            return newest.LinearVelocity;
        }

        public static Vector3 SpeedOf(Puck puck) => SpeedOf(puck, out _);

        private static readonly AccessTools.FieldRef<SynchronizedObject, SynchronizedObjectInterpolator> Interpolator = Field<SynchronizedObject, SynchronizedObjectInterpolator>("clientInterpolator");
        private static readonly AccessTools.FieldRef<SynchronizedObjectInterpolator, SynchronizedObjectSampleRing> Samples = Field<SynchronizedObjectInterpolator, SynchronizedObjectSampleRing>("samples");

        /// <summary>One of the game's own fields, or nothing if a later version of the game doesn't have it.</summary>
        private static AccessTools.FieldRef<T, F> Field<T, F>(string name) where T : class
        {
            var field = AccessTools.Field(typeof(T), name);
            if (field?.FieldType == typeof(F)) return AccessTools.FieldRefAccess<T, F>(field);
            Log.Warn($"{typeof(T).Name}.{name} was not found, so the ring where the volleyball comes down is not exact");
            return null;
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
            landing?.Remove();
            if (original) original.enabled = true;
            if (ball) Destroy(ball);
            if (trail) Destroy(trail.gameObject);
        }
    }
}
