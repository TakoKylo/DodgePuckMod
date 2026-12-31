using System.Collections.Generic;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>What there is in the arena and isn't to be seen for now. Nothing happens to its colliders.</summary>
    internal sealed class PutAway
    {
        private readonly List<Renderer> hidden = new List<Renderer>();
        private readonly List<GameObject> off = new List<GameObject>();

        public int Count => hidden.Count + off.Count;

        public void Add(Renderer part)
        {
            if (part.forceRenderingOff) return;
            // What the game has joined into one mesh stays as large as it is when Competitive Adjustments resizes the
            // arena. So that mod draws it itself, hidden or not, unless its object is off. These have nothing else on them.
            if (part.isPartOfStaticBatch && part.gameObject.activeSelf)
            {
                part.gameObject.SetActive(false);
                off.Add(part.gameObject);
                return;
            }
            part.forceRenderingOff = true;
            hidden.Add(part);
        }

        public void BringBack()
        {
            foreach (var part in hidden)
                if (part) part.forceRenderingOff = false;
            foreach (var part in off)
                if (part) part.SetActive(true);
            hidden.Clear();
            off.Clear();
        }
    }
}
