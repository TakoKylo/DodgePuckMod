using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Server: what the ball, the players and their sticks run into on the volleyball court. The walls, the roof and
    /// the net are everything to the game that the rink's boards are (layer, tag and material). The net goes down to
    /// the floor, so nothing gets under it, and its top is round, so nothing stays up there.
    /// </summary>
    internal sealed class Cage
    {
        public const float NetThickness = 0.1f;

        private const float Thickness = 3f;     // a fast ball must not get through in one step
        private const float Below = 1f;         // they start this far under the floor

        private static GameObject net, around;
        private readonly GameObject walls;

        public static bool IsNet(GameObject thing) => thing == net;

        /// <summary>Which one it is that pushes something this way, as the court has it.</summary>
        public static Wall WallOf(GameObject thing, Vector3 push)
        {
            if (thing != around) return Wall.None;
            float x = Mathf.Abs(push.x), z = Mathf.Abs(push.z);
            return Mathf.Abs(push.y) > Mathf.Max(x, z) ? Wall.Roof : x > z ? Wall.Side : Wall.Back;
        }

        public Cage(Level level, VolleyCourt court)
        {
            var found = level.transform.Find("Rink/Colliders/Barrier Collider");
            if (!found || !found.TryGetComponent<Collider>(out var boards))
            {
                Log.Warn("the rink's boards were not found, so there are no walls and no net");
                return;
            }
            around = walls = Part("Volleyball Walls", level.transform, boards);
            float high = VolleyCourt.Roof + Below, middle = VolleyCourt.Roof / 2f - Below / 2f, wide = 2f * (court.HalfWidth + Thickness), full = 2f * (court.HalfLength + Thickness);
            foreach (int side in new[] { 1, -1 })
            {
                Box(walls, boards, new Vector3(side * (court.HalfWidth + Thickness / 2f), middle, 0f), new Vector3(Thickness, high, full));
                Box(walls, boards, new Vector3(0f, middle, side * (court.HalfLength + Thickness / 2f)), new Vector3(wide, high, Thickness));
            }
            Box(walls, boards, new Vector3(0f, VolleyCourt.Roof + Thickness / 2f, 0f), new Vector3(wide, Thickness, full));

            net = Part("Volleyball Net", walls.transform, boards);
            float top = court.NetHeight - NetThickness / 2f;
            Box(net, boards, new Vector3(0f, (top - Below) / 2f, 0f), new Vector3(2f * court.HalfWidth, top + Below, NetThickness));
            var tape = net.AddComponent<CapsuleCollider>();
            tape.direction = 0;     // along x
            tape.center = new Vector3(0f, top, 0f);
            tape.radius = NetThickness / 2f;
            tape.height = 2f * court.HalfWidth + NetThickness;
            Like(tape, boards);
        }

        private static GameObject Part(string name, Transform parent, Collider boards)
        {
            var part = new GameObject(name) { layer = boards.gameObject.layer, tag = boards.tag };
            part.transform.SetParent(parent, false);
            return part;
        }

        private static void Box(GameObject part, Collider boards, Vector3 centre, Vector3 size)
        {
            var box = part.AddComponent<BoxCollider>();
            box.center = centre;
            box.size = size;
            Like(box, boards);
        }

        private static void Like(Collider part, Collider boards)
        {
            part.sharedMaterial = boards.sharedMaterial;
            part.contactOffset = boards.contactOffset;
        }

        public void Remove()
        {
            if (walls) Object.Destroy(walls);
            net = around = null;
        }
    }
}
