using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Server: the gym has square corners where the rink's boards are round, so straight walls stand in
    /// for the boards while the mode runs. They take over everything that makes the boards what they are
    /// to the game (collider layer, tag and material), so balls and sticks meet them just the same.
    /// </summary>
    internal sealed class Walls
    {
        private const float Thickness = 3f;     // a fast ball must not get through in one step

        private readonly Collider boards;
        private readonly GameObject straight;

        public Walls(Level level)
        {
            var found = level.transform.Find("Rink/Colliders/Barrier Collider");
            if (!found || !found.TryGetComponent(out boards))
            {
                Log.Warn("the rink's boards were not found, so the corners stay round");
                return;
            }
            straight = new GameObject("Dodgeball Walls") { layer = boards.gameObject.layer, tag = boards.tag };
            straight.transform.SetParent(level.transform, false);
            float bottom = Arena.ToCourt(boards.bounds.min).y, top = Arena.ToCourt(boards.bounds.max).y, middle = (bottom + top) / 2f, high = top - bottom;
            foreach (int side in new[] { 1, -1 })
            {
                Add(new Vector3(side * (Court.HalfWidth + Thickness / 2f), middle, 0f), new Vector3(Thickness, high, 2f * (Court.HalfLength + Thickness)));
                Add(new Vector3(0f, middle, side * (Court.HalfLength + Thickness / 2f)), new Vector3(2f * (Court.HalfWidth + Thickness), high, Thickness));
            }
            boards.enabled = false;
        }

        private void Add(Vector3 centre, Vector3 size)
        {
            var wall = straight.AddComponent<BoxCollider>();
            wall.center = centre;
            wall.size = size;
            wall.sharedMaterial = boards.sharedMaterial;
            wall.contactOffset = boards.contactOffset;
        }

        public void Remove()
        {
            if (boards) boards.enabled = true;
            if (straight) Object.Destroy(straight);
        }
    }
}
