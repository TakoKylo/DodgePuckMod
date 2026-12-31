using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// What there is to see while somebody chooses a position. The game shows its rink from the far end of the hall. From
    /// there the volleyball court is small and its positions are on top of each other, so for that the view comes closer:
    /// to above the middle of the team's own end wall, right under the netting.
    /// </summary>
    internal static class PositionCamera
    {
        private const float UnderRoof = 0.8f, FromWall = 0.5f;
        private const float Lowest = 0.75f;     // where the last positions are in the picture: 0 is its middle, 1 its lower edge

        private sealed class View
        {
            public BaseCamera Camera;
            public Vector3 Place;           // where the game has it, in its parent
            public Quaternion Looks;
        }

        private static readonly List<View> moved = new List<View>();

        /// <param name="near">From 0, where the game has it, to 1, at the court.</param>
        public static void Place(VolleyCourt court, float near)
        {
            if (moved.Count == 0)
                moved.AddRange(Object.FindObjectsByType<BaseCamera>(FindObjectsInactive.Include)
                    .Where(camera => camera.Type == GameCameraType.BluePositionSelection || camera.Type == GameCameraType.RedPositionSelection)
                    .Select(camera => new View { Camera = camera, Place = camera.transform.localPosition, Looks = camera.transform.localRotation }));
            float way = Mathf.SmoothStep(0f, 1f, near);
            foreach (var view in moved)
            {
                if (!view.Camera) continue;
                var own = view.Camera.transform;
                own.localPosition = view.Place;
                own.localRotation = view.Looks;
                bool blue = view.Camera.Type == GameCameraType.BluePositionSelection;
                var at = new Vector3(0f, VolleyCourt.Roof - UnderRoof, (blue ? 1f : -1f) * (court.HalfLength - FromWall));
                float toLast = Mathf.Atan2(at.y, court.HalfLength * (1f - VolleyCourt.LastRow) - FromWall) * Mathf.Rad2Deg;
                var looks = Quaternion.Euler(toLast - Lowest * view.Camera.UnityCamera.fieldOfView / 2f, blue ? 180f : 0f, 0f);
                own.SetPositionAndRotation(Vector3.Lerp(own.position, Arena.ToWorld(at), way), Quaternion.Slerp(own.rotation, looks, way));
            }
        }

        public static void PutBack()
        {
            foreach (var view in moved)
            {
                if (!view.Camera) continue;
                view.Camera.transform.localPosition = view.Place;
                view.Camera.transform.localRotation = view.Looks;
            }
            moved.Clear();
        }
    }
}
