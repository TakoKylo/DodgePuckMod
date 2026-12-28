using System.Collections.Generic;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// The part of the floor that is in play: a rectangle around the middle, from the boards to the back
    /// lines. In sudden death it shrinks and its corners round off, until it is the centre circle.
    /// </summary>
    internal struct Area
    {
        private const int CornerSteps = 12;

        /// <summary>From the middle to its sides and to its back lines, and the radius of its corners.</summary>
        public float Side, Back, Corner;

        public bool IsCircle => Corner > 0f && Side - Corner < 0.01f && Back - Corner < 0.01f;

        /// <summary>How far outside it a point on the floor is, negative inside.</summary>
        public float Outside(Vector3 at)
        {
            float x = Mathf.Abs(at.x) - (Side - Corner), z = Mathf.Abs(at.z) - (Back - Corner);
            return new Vector2(Mathf.Max(0f, x), Mathf.Max(0f, z)).magnitude + Mathf.Min(0f, Mathf.Max(x, z)) - Corner;
        }

        /// <summary>The way out over the nearest edge.</summary>
        public Vector3 Outwards(Vector3 at)
        {
            float x = Mathf.Abs(at.x) - (Side - Corner), z = Mathf.Abs(at.z) - (Back - Corner);
            var way = x > 0f && z > 0f ? new Vector3(x, 0f, z).normalized : x > z ? Vector3.right : Vector3.forward;
            return new Vector3(way.x * Mathf.Sign(at.x), 0f, way.z * Mathf.Sign(at.z));
        }

        /// <summary>The point itself, or the nearest one in the area.</summary>
        public Vector3 Nearest(Vector3 at)
        {
            float outside = Outside(at);
            return outside <= 0f ? at : at - Outwards(at) * outside;
        }

        /// <summary>The same shape with its edge this much further in.</summary>
        public Area Inset(float by) => new Area { Side = Mathf.Max(0f, Side - by), Back = Mathf.Max(0f, Back - by), Corner = Mathf.Max(0f, Corner - by) };

        /// <summary>
        /// Its edge moved outwards, once around from the middle of the +x side. Always as many points, and
        /// two of them on the centre line, so that the outlines of two areas can be joined up.
        /// </summary>
        public List<Vector2> Outline(float outwards = 0f)
        {
            var outline = new List<Vector2> { new Vector2(Side + outwards, 0f) };
            for (int corner = 0; corner < 4; corner++)
            {
                if (corner == 2) outline.Add(new Vector2(-Side - outwards, 0f));
                float x = corner == 0 || corner == 3 ? 1f : -1f, z = corner < 2 ? 1f : -1f;
                for (int i = 0; i <= CornerSteps; i++)
                {
                    float angle = (corner + i / (float)CornerSteps) * Mathf.PI / 2f;
                    outline.Add(new Vector2(x * (Side - Corner) + (Corner + outwards) * Mathf.Cos(angle), z * (Back - Corner) + (Corner + outwards) * Mathf.Sin(angle)));
                }
            }
            outline.Add(outline[0]);
            return outline;
        }
    }
}
