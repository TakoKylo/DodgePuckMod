using System.Collections;
using System.Diagnostics;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// The volleyball court, up in the gym for as long as that is played: walls, netting over them, the net, other paint
    /// on the floor and what teams need beside it. It comes ready made in volley\volley.bundle, from the same programs as
    /// the gym (tools\gym, "volley"). In front of everybody's eyes the walls come up out of the floor and the netting down
    /// from the roof, and once dodgeball is on again they go back there.
    ///
    /// Without the gym, which takes a moment to load, there is a plain one: lines on the ice, a net, and thin sheets for
    /// walls. Nobody should run into something they can't see.
    /// </summary>
    internal static class VolleyView
    {
        // The size it is made in: the same as in the builder (Hall.Volley.cs). The rest is made to fit.
        private const float MadeHalfWidth = 9f, MadeHalfLength = 14f, MadeNet = 2.2f;

        /// <summary>What a wall is made of, from the floor up: pads to here, panes to there, and then netting.</summary>
        public const float PadsTop = 1.3f, PanesTop = 6f;

        // How far away from its place a part is out of sight: under the floor, or over the roof.
        private const float WallsAway = 10.5f, NettingAway = 6.2f, NetAway = 2.5f, ThingsAway = 2.8f;
        private const float UpSeconds = 1.7f, DownSeconds = 1.1f;

        // What stands beside the court doesn't go any further out than this: there the hall's own walls begin.
        private const float LastX = 20.5f, LastZ = 44f;

        private const int Hits = 4;     // so many balls that hit the net are still swinging in its shader

        private static readonly int Field = Shader.PropertyToID("_Volley"), HitsName = Shader.PropertyToID("_VolleyHits"), Clock = Shader.PropertyToID("_Time");

        private static readonly Unpacked loaded = new Unpacked();
        private static GameObject prefab;
        private static Material floor, skin, spot;
        private static AssetBundleCreateRequest opened;
        private static AssetBundleRequest reading;
        private static bool loading, tried;

        private static Transform hall;
        private static VolleyCourt court;
        private static bool wanted;

        private static GameObject set, plain;
        private static Transform walls, netting, net, things, banners;
        private static Mesh plainMesh;
        private static float up;                // 0 out of sight, 1 where it belongs

        private static readonly Vector4[] hits = new Vector4[Hits];
        private static int lastHit;

        /// <summary>What a volleyball and the dark spot under it are made of. Null as long as that isn't loaded.</summary>
        public static (Material skin, Material spot) Ball => (skin, spot);

        /// <summary>
        /// The gym is up. Now is the time to load what volleyball needs, also while it is dodgeball that is on. Otherwise the
        /// first change would have to wait for it, with everybody between walls that they can't see yet.
        /// </summary>
        public static void GetReady(Transform where)
        {
            hall = where;
            if (!loading && !tried) Runner.Run(Load());
        }

        /// <summary>Has it put up in the hall. If it is up already, only what has changed.</summary>
        public static void Show(Transform where, VolleyCourt now)
        {
            if (wanted && hall == where && court.Equals(now)) return;
            hall = where;
            court = now;
            wanted = true;
            HockeyGoals.Hide(hall.parent);
            PositionSpots.Place(now);
            DropPlain();
            if (!loading && !tried) Runner.Run(Load());
            if (set) Fit();
            Tick();
        }

        /// <summary>It goes down again, while the gym stays.</summary>
        public static void Hide()
        {
            if (!wanted) return;
            wanted = false;
            DropPlain();
            HockeyGoals.BringBack();
            PositionSpots.PutBack();
        }

        /// <summary>The gym goes, and it goes with that: at once.</summary>
        public static void TakeDown()
        {
            Hide();
            if (set) Object.Destroy(set);
            set = null;
            hall = null;
            up = 0f;
            PositionCamera.PutBack();
            if (loading) return;    // and then it goes as soon as it is there
            Free();
        }

        /// <summary>For when the mod goes, and nobody is left to wait for what is still being loaded.</summary>
        public static void Clean()
        {
            TakeDown();
            if (!loading) return;
            if (reading != null) _ = reading.allAssets;
            if (opened != null && opened.assetBundle) opened.assetBundle.Unload(true);
            opened = null;
            reading = null;
            loading = false;
            Free();
        }

        // ---- the file ----

        private static IEnumerator Load()
        {
            loading = tried = true;
            var watch = Stopwatch.StartNew();
            string path = Bundle.Find("volley", "volley.bundle");
            if (path != null)
            {
                opened = AssetBundle.LoadFromFileAsync(path);
                yield return opened;
                if (opened.assetBundle)
                {
                    reading = opened.assetBundle.LoadAllAssetsAsync<Object>();
                    yield return reading;
                    Take(reading.allAssets);
                    opened.assetBundle.Unload(false);
                    Log.Info($"volleyball court loaded in {watch.ElapsedMilliseconds} ms");
                }
                else Log.Warn("the game could not open " + path);
                opened = null;
                reading = null;
            }
            loading = false;
            if (!hall) Free();
            else if (wanted) BallView.Repaint();
        }

        private static void Take(Object[] all)
        {
            Material Find(string name) => all.OfType<Material>().FirstOrDefault(one => one.name == name);
            foreach (var material in all.OfType<Material>()) loaded.Add(material);
            foreach (var made in all.OfType<GameObject>()) loaded.Add(made);
            prefab = all.OfType<GameObject>().FirstOrDefault(made => made.name == "Volley");
            (floor, skin, spot) = (Find("Volleyball Floor"), Find("Volleyball"), Find("Volleyball Spot"));
            if (skin && !(skin.shader.isSupported && spot && spot.shader.isSupported)) skin = null;
            if (prefab && floor && floor.shader.isSupported && prefab.GetComponentsInChildren<MeshRenderer>(true).All(part => !part.sharedMaterial || part.sharedMaterial.shader.isSupported)) return;
            Log.Warn("the volleyball court can't be drawn, using a plain one");
            prefab = null;
        }

        private static void Free()
        {
            loaded.Free();
            prefab = null;
            floor = skin = spot = null;
            tried = false;
        }

        // ---- every frame ----

        public static void Tick()
        {
            if (!hall) return;
            if (wanted && !set)
            {
                if (Gym.IsUp && prefab) PutUp();
                else if (!plain && !(Gym.IsUp && loading)) PutPlain();
            }
            float goes = wanted && set ? 1f : 0f;
            if (up != goes)
            {
                up = Mathf.MoveTowards(up, goes, Time.unscaledDeltaTime / (wanted ? UpSeconds : DownSeconds));
                Place();
            }
            if (up > 0f) PositionCamera.Place(court, up);
            else PositionCamera.PutBack();
            HockeyGoals.Tick();
            PositionSpots.Tick();
        }

        private static void PutUp()
        {
            set = Object.Instantiate(prefab, hall, false);
            set.name = "Volleyball Court";
            walls = set.transform.Find("Walls");
            netting = set.transform.Find("Netting");
            net = set.transform.Find("Net");
            things = set.transform.Find("Beside");
            banners = set.transform.Find("Banners");
            Gym.Furnish(set);
            Fit();
            // Whoever has come in just now only sees that everything is there.
            up = plain ? 1f : 0f;
            DropPlain();
            Place();
        }

        /// <summary>
        /// Each part in its turn: the paint, the walls, what stands beside them, the netting and the net. On the hall's
        /// end walls banners roll down over the name of the other game.
        /// </summary>
        private static void Place()
        {
            float Part(float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, up));
            set.SetActive(up > 0f);
            Gym.Cover(up > 0f ? floor : null);
            float stand = Part(0.08f, 0.8f), painted = Part(0f, 0.45f);
            walls.localPosition = Vector3.down * (WallsAway * (1f - stand));
            things.localPosition = Vector3.down * (ThingsAway * (1f - Part(0.3f, 0.75f)));
            netting.localPosition = Vector3.up * (NettingAway * (1f - Part(0.35f, 0.9f)));
            net.localPosition = Vector3.down * (NetAway * (1f - Part(0.6f, 1f)));
            foreach (Transform banner in banners) banner.localScale = new Vector3(1f, Mathf.Max(0.001f, Part(0.2f, 0.85f)), 1f);
            floor.SetVector(Field, new Vector4(court.HalfWidth * painted, court.HalfLength * painted, court.NetHeight, stand));
        }

        /// <summary>To the size the server has it in.</summary>
        private static void Fit()
        {
            float wide = court.HalfWidth / MadeHalfWidth, along = court.HalfLength / MadeHalfLength;
            walls.localScale = netting.localScale = new Vector3(wide, 1f, along);
            net.localScale = new Vector3(wide, court.NetHeight / MadeNet, 1f);
            var made = prefab.transform.Find("Beside");
            for (int i = 0; i < made.childCount; i++)
            {
                var thing = things.GetChild(i);
                var at = made.GetChild(i).localPosition;
                // As far from its wall as it was. What the hall has no room for stays away.
                if (Mathf.Abs(at.x) > MadeHalfWidth) at.x += Mathf.Sign(at.x) * (court.HalfWidth - MadeHalfWidth);
                if (Mathf.Abs(at.z) > MadeHalfLength) at.z += Mathf.Sign(at.z) * (court.HalfLength - MadeHalfLength);
                thing.localPosition = at;
                thing.gameObject.SetActive(Mathf.Abs(at.x) < LastX && Mathf.Abs(at.z) < LastZ);
            }
            if (up > 0f) Place();
        }

        // ---- the net ----

        /// <summary>A ball has hit the net. It gives way there, and swings.</summary>
        /// <param name="at">On the court.</param>
        /// <param name="hard">How fast it came, to the side that has +z if that is more than 0.</param>
        public static void HitNet(Vector3 at, float hard)
        {
            if (!set) return;
            lastHit = (lastHit + 1) % Hits;
            float deep = Mathf.Sign(hard) * Mathf.Clamp(Mathf.Abs(hard) * 0.06f, 0.08f, 0.55f);
            hits[lastHit] = new Vector4(at.x / net.localScale.x, Mathf.Min(at.y / net.localScale.y, MadeNet), deep, Shader.GetGlobalVector(Clock).y);
            Shader.SetGlobalVectorArray(HitsName, hits);
        }

        // ---- without the gym ----

        private static void PutPlain()
        {
            var white = new Color(0.93f, 0.92f, 0.88f);
            float x = court.HalfWidth, z = court.HalfLength, top = court.NetHeight;
            const float y = 0.045f, line = 0.05f;
            var model = new Solid();
            foreach (int side in new[] { 1, -1 })
            {
                var team = PlayerUtils.GetTeamColor(side > 0 ? PlayerTeam.Blue : PlayerTeam.Red).linear;
                model.Paint(new Color(team.r, team.g, team.b, 0.3f), y - 0.005f, -x, 0f, x, side * z);
                model.Paint(white, y, -x, side * (z - 2f * line), x, side * z);
                model.Paint(white, y, -x, side * z / 3f - line, x, side * z / 3f + line);
                model.Paint(white, y, side * (x - 2f * line), -z, side * x, z);
                // The walls: nearly clear, with a pad along the floor and an edge at the top
                foreach (var (from, to) in new[] { (new Vector2(side * x, -z), new Vector2(side * x, z)), (new Vector2(-x, side * z), new Vector2(x, side * z)) })
                {
                    model.Sheet(new Color(0.55f, 0.65f, 0.75f, 0.10f), from, to, PadsTop, PanesTop);
                    model.Sheet(new Color(0.2f, 0.25f, 0.33f, 0.6f), from, to, 0f, PadsTop);
                    model.Sheet(new Color(0.3f, 0.34f, 0.4f, 0.8f), from, to, PanesTop, PanesTop + 0.06f);
                }
            }
            model.Paint(white, y, -x, -line, x, line);
            Vector2 left = new Vector2(-x, 0f), right = new Vector2(x, 0f);
            model.Sheet(new Color(0.12f, 0.13f, 0.15f, 0.35f), left, right, 0f, top - 0.07f);
            model.Sheet(white, left, right, top - 0.07f, top);
            plainMesh = model.ToMesh("Volleyball Court");
            plain = Look.Place(hall, "Plain Volleyball Court", plainMesh, Look.Clear).gameObject;
        }

        private static void DropPlain()
        {
            if (plain) Object.Destroy(plain);
            if (plainMesh) Object.Destroy(plainMesh);
            plain = null;
            plainMesh = null;
        }
    }
}
