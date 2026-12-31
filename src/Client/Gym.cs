using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Dodgeball
{
    /// <summary>
    /// The school gym the court is in, with all that stands around in it and the winter evening outside. It comes ready
    /// made in the folder gym: modelled around what stays of the arena (lamps, crowd, speakers, scoreboards, goals), with
    /// the light of those lamps worked out beforehand. The lines are painted by the floor's shader, where the server has
    /// them. It is made by the programs in tools\gym. The wood is from the ice skin the first dodgeball servers used,
    /// "Ponce's Dodgeball Court". For volleyball it stays up, and <see cref="VolleyView"/> puts that court in it.
    /// </summary>
    internal static class Gym
    {
        /// <summary>
        /// gym.bundle is the gym itself. The shapes and pictures it is made of are in gym-1.bundle and so on: packed as
        /// tightly as they are, one file would take the game several times as long to unpack.
        /// </summary>
        private const int Parts = 7;

        /// <summary>The windows are high up: from below their sills nobody sees what is outside and lower than those.</summary>
        private const float Sill = 6.2f;

        /// <summary>How high the glass round the rink reaches. The gym has none, but see <see cref="StandClear"/>.</summary>
        private const float GlassTop = 3.63f;

        private static readonly List<(Transform hand, Func<DateTime, float> turned)> hands = new List<(Transform, Func<DateTime, float>)>();
        private static readonly int Shrink = Shader.PropertyToID("_DodgeballShrink"), Shift = Shader.PropertyToID("_DodgeballShift");
        private static readonly Unpacked loaded = new Unpacked();
        private static AssetBundleCreateRequest[] opened;
        private static AssetBundleRequest reading;
        private static bool wanted, loading;
        private static GameObject prefab, gym;
        private static Material floor;
        private static Renderer ground;         // what has that material
        private static Renderer[] shell = Array.Empty<Renderer>(), low = Array.Empty<Renderer>();
        private static bool shellOff, lowOff;
        private static (float bias, float near) detailFor;
        private static int second;

        /// <summary>It is there and can be seen.</summary>
        public static bool IsUp => gym;

        /// <summary>Gets it from its files, in the background, over some frames. If something is wrong with them, that is in the log.</summary>
        public static IEnumerator Load()
        {
            wanted = true;
            // One that was called off goes on, it can't be stopped. What it brings is as good.
            while (loading) yield return null;
            if (prefab || !wanted) yield break;

            var paths = Enumerable.Range(0, Parts + 1).Select(i => Bundle.Find("gym", i == 0 ? "gym.bundle" : $"gym-{i}.bundle")).ToArray();
            if (paths.Contains(null)) yield break;
            loading = true;
            opened = paths.Select(path => AssetBundle.LoadFromFileAsync(path)).ToArray();
            foreach (var one in opened) yield return one;
            int closed = Array.FindIndex(opened, one => !one.assetBundle);
            if (closed < 0)
            {
                reading = opened[0].assetBundle.LoadAllAssetsAsync<GameObject>();
                yield return reading;
                prefab = reading.allAssets.OfType<GameObject>().FirstOrDefault();
                if (prefab) loaded.Add(prefab);
                reading = null;
            }
            else Log.Warn("the game could not open " + paths[closed]);
            Close(false);
            if (!wanted) TakeDown();
        }

        private static void Close(bool everything)
        {
            foreach (var one in opened)
                if (one.assetBundle) one.assetBundle.Unload(everything);
            opened = null;
            loading = false;
        }

        /// <summary>Puts it up, once it is loaded. False if that can't be done: a file is missing, or the graphics card can't draw it.</summary>
        public static bool PutUp(Transform parent)
        {
            if (!prefab) return false;
            if (prefab.GetComponentsInChildren<MeshRenderer>(true).Any(part => !part.sharedMaterial.shader.isSupported))
            {
                Log.Warn("the graphics card can't draw the gym");
                TakeDown();
                return false;
            }

            gym = Object.Instantiate(prefab, parent, false);
            var parts = gym.GetComponentsInChildren<MeshRenderer>(true);
            ground = parts.First(part => part.name == "Floor");
            floor = ground.sharedMaterial;
            Ball.Reflect(floor.GetTexture("_Mirror"));

            // The clocks on the walls, and the one on the school's tower
            foreach (var hand in gym.GetComponentsInChildren<Transform>(true))
            {
                if (hand.name == "Hour") hands.Add((hand, now => (float)now.TimeOfDay.TotalHours % 12f * 30f));
                if (hand.name == "Minute") hands.Add((hand, now => (now.Minute + now.Second / 60f) * 6f));
                if (hand.name == "Second") hands.Add((hand, now => now.Second * 6f));
            }
            foreach (var part in parts) StandClear(part);
            second = -1;
            detailFor = default;
            Tick();

            shell = Outside("Shell");
            low = Outside("Low");
            RenderPipelineManager.beginCameraRendering += OnDrawing;
            return true;
        }

        /// <summary>
        /// Competitive Adjustments can make the glass behind the hockey goals higher, and pulls up with it whatever stands at
        /// the rink's ends and is about as high as the glass: here the net, doors, wall bars, posters. So those say that they
        /// are taller than they are.
        /// </summary>
        private static void StandClear(MeshRenderer part)
        {
            float top = gym.transform.InverseTransformPoint(part.bounds.max).y;
            if (Mathf.Abs(top - GlassTop) > 1f) return;
            var bounds = part.localBounds;
            if (hands.Any(one => part.transform.IsChildOf(one.hand))) bounds.Expand(8f);     // what is up for these now is down later
            else bounds.Encapsulate(bounds.center + part.transform.InverseTransformDirection(4f * Vector3.up));
            part.localBounds = bounds;
        }

        /// <summary>The lines, where this court has them.</summary>
        public static void Paint(Court court)
        {
            if (!floor) return;
            floor.SetFloat("_BackLine", court.BackLine);
            floor.SetFloat("_DottedLine", court.DottedLine);
        }

        /// <summary>
        /// Has the floor look like another one, made of the same boards in the same light, or like itself again with null.
        /// </summary>
        public static void Cover(Material other)
        {
            if (!ground || ground.sharedMaterial == (other ? other : floor)) return;
            ground.sharedMaterial = other ? other : floor;
            if (!other) return;
            foreach (int picture in floor.GetTexturePropertyNameIDs())
                if (other.HasTexture(picture)) other.SetTexture(picture, floor.GetTexture(picture));
        }

        /// <summary>
        /// Takes something in that has been put up in the hall and is made of the same things: its pieces without a
        /// material get that of the gym's pieces with their name.
        /// </summary>
        public static void Furnish(GameObject more)
        {
            var own = prefab.GetComponentsInChildren<MeshRenderer>(true).GroupBy(part => part.name).ToDictionary(same => same.Key, same => same.First().sharedMaterial);
            foreach (var part in more.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!part.sharedMaterial && own.TryGetValue(part.name, out var material)) part.sharedMaterial = material;
                StandClear(part);
            }
            detailFor = default;
        }

        /// <summary>Frees the memory. What was put up has to be gone already. What is still being loaded goes once it is there.</summary>
        public static void TakeDown()
        {
            wanted = false;
            RenderPipelineManager.beginCameraRendering -= OnDrawing;
            Ball.Reflect(null);
            hands.Clear();
            shell = low = Array.Empty<Renderer>();
            shellOff = lowOff = false;
            prefab = gym = null;
            floor = null;
            ground = null;
            loaded.Free();
        }

        /// <summary>For when the mod goes, and nobody is left to wait for what is still being loaded.</summary>
        public static void Clean()
        {
            TakeDown();
            if (!loading) return;
            if (reading != null) _ = reading.allAssets;
            reading = null;
            Close(true);
        }

        /// <summary>The clocks show the player's own time, and the graphics settings may have changed.</summary>
        public static void Tick()
        {
            if (!gym) return;
            SetDetail();
            var now = DateTime.Now;
            if (now.Second == second) return;
            second = now.Second;
            foreach (var (hand, turned) in hands)
                if (hand) hand.localRotation = Quaternion.Euler(0f, 0f, -turned(now));
        }

        /// <summary>
        /// What stands around is there twice, in full and rough, and the game draws one or the other by how large it
        /// looks. The graphics settings bend that a lot, so here it is set in metres. With the best ones a thing goes over
        /// where a pixel is 3 cm of it, or 24 m away: that is what the rough ones are made for.
        /// </summary>
        private static void SetDetail()
        {
            float bias = QualitySettings.lodBias;
            float near = bias < 0.5f ? 9f : bias < 1f ? 16f : Mathf.Clamp(Screen.height / 60f, 16f, 24f);
            if (detailFor == (bias, near)) return;
            detailFor = (bias, near);
            foreach (var group in gym.transform.parent.GetComponentsInChildren<LODGroup>(true))
            {
                var levels = group.GetLODs();
                if (levels.Length < 2) continue;
                // The game measures a thing anew when this is set, and StandClear has made some look taller than they are
                float size = group.size;
                var middle = group.localReferencePoint;
                levels[0].screenRelativeTransitionHeight = Mathf.Clamp(size * bias / (2f * near + size), 0.01f, 0.95f);
                group.SetLODs(levels);
                group.size = size;
                group.localReferencePoint = middle;
            }
        }

        /// <summary>The parts of what is outside whose names begin like this.</summary>
        private static Renderer[] Outside(string name)
        {
            var outside = gym.transform.Find("Outside");
            if (!outside) return Array.Empty<Renderer>();
            return outside.Cast<Transform>().Where(part => part.name.StartsWith(name)).SelectMany(part => part.GetComponentsInChildren<Renderer>(true)).ToArray();
        }

        /// <summary>
        /// What can't be seen from inside isn't drawn for a camera that is there: the hall's outer walls and its roof
        /// under snow, and for everybody on the court most of the car park, the school and the ground.
        /// </summary>
        private static void OnDrawing(ScriptableRenderContext context, Camera camera)
        {
            var at = Arena.ToCourt(camera.transform.position);
            bool inside = Mathf.Abs(at.x) < 33.7f && at.y < 13.2f && Mathf.Abs(at.z) < 52.5f;
            Leave(shell, inside, ref shellOff);
            Leave(low, inside && at.y < Sill, ref lowOff);
        }

        private static void Leave(Renderer[] parts, bool off, ref bool isOff)
        {
            if (off == isOff) return;
            isOff = off;
            foreach (var part in parts)
                if (part) part.forceRenderingOff = off;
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

        /// <summary>Only the lines, for on the ice while there is no gym.</summary>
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
