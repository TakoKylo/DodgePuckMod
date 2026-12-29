using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dodgeball
{
    /// <summary>
    /// The school gym the court is in. It comes ready made in gym\gym.bundle: modelled around what stays of
    /// the arena (lamps, bleachers, crowd, speakers, scoreboards, goals), with the light of those lamps worked
    /// out beforehand. The lines are painted by the floor's shader, where the server has them.
    /// It is made by the programs in dodgeball-tools\gym. The wood is from the ice skin the first dodgeball
    /// servers used, "Ponce's Dodgeball Court".
    /// </summary>
    internal static class Gym
    {
        // What came out of the bundle, to be let go of again
        private static readonly HashSet<Object> loaded = new HashSet<Object>();
        private static readonly List<Transform> hands = new List<Transform>();
        private static readonly int Shrink = Shader.PropertyToID("_DodgeballShrink"), Shift = Shader.PropertyToID("_DodgeballShift");
        private static int minute;

        /// <summary>Puts the gym up. False if that can't be done: its file is missing, or the graphics card can't draw it.</summary>
        public static bool PutUp(Transform parent, Court court)
        {
            var bundle = Bundle.Open("gym", "gym.bundle");
            if (!bundle) return false;
            var prefab = bundle.LoadAllAssets<GameObject>().FirstOrDefault();
            bundle.Unload(false);
            if (!prefab) return false;

            loaded.Add(prefab);
            bool drawable = true;
            Texture mirror = null;
            foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                loaded.Add(renderer.GetComponent<MeshFilter>().sharedMesh);
                loaded.Add(material);
                loaded.Add(material.shader);
                foreach (int picture in material.GetTexturePropertyNameIDs()) loaded.Add(material.GetTexture(picture));
                drawable &= material.shader.isSupported;
                if (renderer.name != "Floor") continue;
                mirror = material.GetTexture("_Mirror");
                material.SetFloat("_BackLine", court.BackLine);
                material.SetFloat("_DottedLine", court.DottedLine);
            }
            if (!drawable)
            {
                Log.Warn("the graphics card can't draw the gym");
                TakeDown();
                return false;
            }

            Ball.Reflect(mirror);
            var gym = Object.Instantiate(prefab, parent, false);
            foreach (var net in gym.GetComponentsInChildren<MeshRenderer>().Where(part => part.name == "Net"))
            {
                // Competitive Adjustments can make the glass behind the hockey goals higher, and takes along what is as
                // high as the glass. This net is, so it would be pulled up in the corners. It says it is taller than it is.
                var bounds = net.localBounds;
                bounds.max += 2f * Vector3.up;
                net.localBounds = bounds;
            }
            hands.AddRange(gym.GetComponentsInChildren<Transform>().Where(part => part.name == "Hour" || part.name == "Minute"));
            minute = -1;
            return true;
        }

        /// <summary>Frees the memory. What was put up has to be gone already.</summary>
        public static void TakeDown()
        {
            Ball.Reflect(null);
            hands.Clear();
            foreach (var thing in loaded)
                if (thing) Object.DestroyImmediate(thing, true);
            loaded.Clear();
        }

        /// <summary>
        /// The light, the lines and the reflections are looked up by the place in the hall as it was made. When the
        /// arena is another size, this tells the shaders of the gym and the balls how to get there.
        /// </summary>
        public static void Measure()
        {
            Shader.SetGlobalVector(Shrink, Arena.WayOnCourt(Vector3.one) - Vector3.one);
            Shader.SetGlobalVector(Shift, Arena.ToCourt(Vector3.zero));
        }

        /// <summary>The clocks on the end walls show the player's own time.</summary>
        public static void TurnClocks()
        {
            var now = DateTime.Now;
            if (now.Minute == minute) return;
            minute = now.Minute;
            foreach (var hand in hands)
                hand.localRotation = Quaternion.Euler(0f, 0f, hand.name == "Hour" ? -30f * (now.Hour + minute / 60f) : -6f * minute);
        }

        /// <summary>Only the lines, for on the ice when there is no gym.</summary>
        public static Solid Lines(Court court)
        {
            var lines = new Solid();
            const float y = 0.04f, half = 0.17f, width = Court.HalfWidth;
            foreach (int side in new[] { 1, -1 })
            {
                var color = side > 0 ? new Color(0.08f, 0.23f, 0.59f) : new Color(0.69f, 0.055f, 0.14f);
                lines.Paint(color, y, -width, side * court.BackLine - half, width, side * court.BackLine + half);
                const int dashes = 11;
                float step = 2f * width / dashes, z = side * court.DottedLine;
                for (int i = 0; i < dashes; i++)
                {
                    float x = -width + (i + 0.5f) * step;
                    lines.Paint(color, y, x - step * 0.37f, z - half, x + step * 0.37f, z + half);
                }
            }
            var purple = new Color(0.43f, 0.055f, 0.63f);
            lines.PaintRing(purple, y, Court.CircleRadius - 0.2f, Court.CircleRadius, 72);
            lines.Paint(purple, y + 0.002f, -width, -half, width, half);
            return lines;
        }
    }
}
