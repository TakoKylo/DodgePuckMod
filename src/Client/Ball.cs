using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Dodgeball
{
    /// <summary>
    /// What a ball looks like: ribbed red rubber with a print, a valve and the marks of a few school years. It
    /// comes ready made in ball\ball.bundle, from the same programs as the gym (dodgeball-tools\gym, "ball"),
    /// with a shader that knows the gym's light. Without that file the balls are plainer ones. A volleyball is the
    /// same with another skin, which comes with that court (<see cref="VolleyView"/>).
    /// </summary>
    internal static class Ball
    {
        private const int Words = 8;    // what somebody wrote on them with a marker: the pictures in the bundle

        private static readonly int Word = Shader.PropertyToID("_Word"), Age = Shader.PropertyToID("_Age"), BackLine = Shader.PropertyToID("_BackLine");
        private static readonly int Mirror = Shader.PropertyToID("_DodgeballMirror"), Hall = Shader.PropertyToID("_DodgeballHall");

        private static AssetBundle bundle;
        private static GameObject prefab;
        private static Material skin, spot;     // a dodgeball's
        private static Mesh plain;
        private static float plainRadius;
        private static bool opened;

        /// <summary>A ball to go inside a puck. The number says which of them it is, the same for everyone.</summary>
        public static GameObject Make(Transform parent, float radius, int layer, ulong number)
        {
            if (!opened) Open();
            if (!prefab) return Plain(parent, radius, layer);
            // The layer is for the ball alone: the dark spot on the floor below it is no puck to the game's options.
            var ball = Object.Instantiate(prefab, parent, false);
            ball.name = "Dodgeball";
            ball.layer = layer;
            ball.transform.localScale = Vector3.one * radius;
            Paint(ball, number);
            return ball;
        }

        /// <summary>
        /// Gives it the skin of the game that is on. That of a volleyball can still be on its way from its file when the
        /// first ball is there, so this comes again.
        /// </summary>
        public static void Paint(GameObject ball, ulong number)
        {
            if (!prefab) return;
            var volley = VolleyView.Ball;
            bool isVolley = Playing.Volleyball && volley.skin;
            foreach (var part in ball.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (part.gameObject != ball) part.sharedMaterial = isVolley ? volley.spot : spot;
                else
                {
                    part.sharedMaterial = isVolley ? volley.skin : skin;
                    var own = new MaterialPropertyBlock();
                    own.SetFloat(Word, number % Words);
                    own.SetFloat(Age, isVolley ? 0.5f : number * 0.382f % 1f);
                    own.SetFloat(BackLine, isVolley ? 0f : Wire.State.Court.BackLine);
                    part.SetPropertyBlock(own);
                }
            }
        }

        private static void Open()
        {
            opened = true;
            bundle = Bundle.Open("ball", "ball.bundle");
            if (bundle) prefab = bundle.LoadAllAssets<GameObject>().FirstOrDefault();
            if (!prefab) return;
            var parts = prefab.GetComponentsInChildren<MeshRenderer>(true);
            if (parts.All(part => part.sharedMaterial.shader.isSupported))
            {
                skin = parts.First(part => part.gameObject == prefab).sharedMaterial;
                spot = parts.FirstOrDefault(part => part.gameObject != prefab)?.sharedMaterial;
                return;
            }
            Log.Warn("the graphics card can't draw the ball, using a plain one");
            prefab = null;
        }

        /// <summary>The weave all over, and the seam where the two halves of the mould met, so you can see it spin.</summary>
        private static GameObject Plain(Transform parent, float radius, int layer)
        {
            if (!plain || plainRadius != radius)
            {
                if (plain) Object.Destroy(plain);
                plain = Model(radius).ToMesh("Dodgeball");
                plainRadius = radius;
            }
            var renderer = Look.Place(parent, "Dodgeball", plain, Look.Picture("ball.png"), layer);
            renderer.shadowCastingMode = ShadowCastingMode.On;
            return renderer.gameObject;
        }

        internal static Solid Model(float radius)
        {
            var model = new Solid();
            model.WrappedBall(new Color(1.3f, 1.3f, 1.3f), radius, 10, 6f, new Color(0.35f, 0.33f, 0.33f), 0.035f);
            return model;
        }

        /// <summary>The gym is up, and this is what it looks like from its middle. Null: it is gone.</summary>
        public static void Reflect(Texture hall)
        {
            Shader.SetGlobalTexture(Mirror, hall);
            Shader.SetGlobalFloat(Hall, hall ? 1f : 0f);
        }

        // ---- the game's option to show hidden pucks ----

        private static readonly List<RenderObjects> spared = new List<RenderObjects>();

        /// <summary>
        /// With that option on, whatever is behind something shows through it as a white shape, and so does a
        /// ball behind another ball. The ball's shader marks where a ball is seen, in the highest bit of the
        /// stencil; this has the option leave those spots out, or undoes it.
        /// </summary>
        public static void SpareFromSilhouettes(bool on)
        {
            if (on == spared.Count > 0) return;
            if (on) spared.AddRange(Resources.FindObjectsOfTypeAll<RenderObjects>().Where(feature => feature.name == "Puck Silhouette" && !feature.settings.stencilSettings.overrideStencilState));
            foreach (var feature in spared)
            {
                if (!feature) continue;
                var stencil = feature.settings.stencilSettings;
                stencil.overrideStencilState = on;
                stencil.stencilReference = on ? 128 : 0;
                stencil.stencilCompareFunction = on ? CompareFunction.Greater : CompareFunction.Always;
                feature.Create();
            }
            if (!on) spared.Clear();
        }

        public static void Clean()
        {
            SpareFromSilhouettes(false);
            if (plain) Object.Destroy(plain);
            if (bundle) bundle.Unload(true);
            plain = null;
            bundle = null;
            prefab = null;
            skin = spot = null;
            opened = false;
        }
    }
}
