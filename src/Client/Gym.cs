using System;
using System.Collections.Generic;
using System.IO;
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
        private static int minute;

        /// <summary>Puts the gym up. False if that can't be done: its file is missing, or the graphics card can't draw it.</summary>
        public static bool PutUp(Transform parent, Court court)
        {
            string path = Plugin.File("gym", "gym.bundle");
            var bundle = IsWhole(path) ? AssetBundle.LoadFromFile(path) : null;
            if (!bundle)
            {
                Log.Warn("no gym, or a damaged one, at " + path);
                return false;
            }
            var prefab = bundle.LoadAllAssets<GameObject>().FirstOrDefault();
            bundle.Unload(false);
            if (!prefab) return false;

            loaded.Add(prefab);
            bool drawable = true;
            foreach (var renderer in prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                var material = renderer.sharedMaterial;
                loaded.Add(renderer.GetComponent<MeshFilter>().sharedMesh);
                loaded.Add(material);
                loaded.Add(material.shader);
                foreach (int picture in material.GetTexturePropertyNameIDs()) loaded.Add(material.GetTexture(picture));
                drawable &= material.shader.isSupported;
                if (renderer.name != "Floor") continue;
                material.SetFloat("_BackLine", court.BackLine);
                material.SetFloat("_DottedLine", court.DottedLine);
            }
            if (!drawable)
            {
                Log.Warn("the graphics card can't draw the gym");
                TakeDown();
                return false;
            }

            var gym = Object.Instantiate(prefab, parent, false);
            hands.AddRange(gym.GetComponentsInChildren<Transform>().Where(part => part.name == "Hour" || part.name == "Minute"));
            minute = -1;
            return true;
        }

        /// <summary>
        /// Whether the file is there with all of its bytes. One that was cut off, by a full disk for instance,
        /// would take the whole game down.
        /// </summary>
        private static bool IsWhole(string path)
        {
            try
            {
                using var file = File.OpenRead(path);
                var start = new byte[80];
                if (file.Read(start, 0, 64) < 64) return false;
                // "UnityFS", a number, two names that end with a zero, and then how long the file is
                int at = 12;
                for (int name = 0; name < 2; name++) at = Array.IndexOf(start, (byte)0, at) + 1;
                long length = 0;
                for (int i = 0; i < 8; i++) length = length << 8 | start[at + i];
                return length == file.Length;
            }
            catch (IOException)
            {
                return false;
            }
        }

        /// <summary>Frees the memory. What was put up has to be gone already.</summary>
        public static void TakeDown()
        {
            hands.Clear();
            foreach (var thing in loaded)
                if (thing) Object.DestroyImmediate(thing, true);
            loaded.Clear();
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
