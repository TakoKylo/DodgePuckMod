using UnityEngine;
using UnityEngine.Rendering;

namespace Dodgeball
{
    /// <summary>Makes a puck look like a dodgeball. It has a trail for as long as it can put someone out.</summary>
    internal sealed class BallView : MonoBehaviour
    {
        private const string PuckMesh = "puck";

        private static Mesh mesh;
        private static float meshRadius;

        private Puck puck;
        private Renderer original;
        private GameObject ball;
        private TrailRenderer trail;     // on its own object, as it would be outlined with the ball

        public static void Dress(Puck puck)
        {
            if (puck && !puck.GetComponent<BallView>()) puck.gameObject.AddComponent<BallView>();
        }

        public static void UndressAll()
        {
            foreach (var puck in PuckRegistry.GetPucks())
                if (puck && puck.TryGetComponent<BallView>(out var view)) Destroy(view);
        }

        public static void Clean()
        {
            if (mesh) Destroy(mesh);
            mesh = null;
        }

        private void Awake()
        {
            puck = GetComponent<Puck>();
            var mine = transform.Find(PuckMesh);
            if (mine) mine.TryGetComponent(out original);
            HidePuck();

            float radius = Wire.State.Court.BallRadius;
            if (!mesh || meshRadius != radius)
            {
                Clean();
                mesh = Model(radius).ToMesh("Dodgeball");
                meshRadius = radius;
            }
            // The puck's own layer, which is what the outline and silhouette options look for.
            var renderer = Look.Place(transform, "Dodgeball", mesh, Look.Picture("ball.png"), original ? original.gameObject.layer : gameObject.layer);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            ball = renderer.gameObject;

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
        }

        private void Update() => trail.emitting = Wire.IsLive(puck);

        // Late, so that it comes after what other mods did in this frame.
        private void LateUpdate() => HidePuck();

        /// <summary>
        /// The puck sits inside the ball, where the game's silhouette option would show it through the ball.
        /// Baseball makes balls out of pucks as well, and shows every puck again when it stops, which is a
        /// frame after dodgeball started. It does that with forceRenderingOff, so this is the other switch.
        /// </summary>
        private void HidePuck()
        {
            if (original && original.enabled) original.enabled = false;
        }

        private void OnDestroy()
        {
            if (original) original.enabled = true;
            if (ball) Destroy(ball);
            if (trail) Destroy(trail.gameObject);
        }

        /// <summary>The weave all over, and the seam where the two halves of the mould met, so you can see it spin.</summary>
        internal static Solid Model(float radius)
        {
            var model = new Solid();
            model.WrappedBall(new Color(1.3f, 1.3f, 1.3f), radius, 10, 6f, new Color(0.35f, 0.33f, 0.33f), 0.035f);
            return model;
        }
    }
}
