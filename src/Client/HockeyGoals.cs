using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dodgeball
{
    /// <summary>Hockey's goals, out of sight during volleyball. They stand behind the walls there, in nobody's way.</summary>
    internal static class HockeyGoals
    {
        /// <summary>
        /// Their frames are all there is on this layer, and cameras leave it out. That way what Competitive Adjustments
        /// draws in their place, in an arena it has resized, isn't seen either, and is still right when they come back.
        /// </summary>
        private static readonly int Frames = LayerMask.GetMask("Goal Frame");

        private static readonly HashSet<Camera> without = new HashSet<Camera>();
        private static readonly PutAway rest = new PutAway();
        private static Renderer[] parts;

        public static void Hide(Transform level)
        {
            if (parts != null) return;
            parts = level.GetComponentsInChildren<Goal>(true).SelectMany(goal => goal.GetComponentsInChildren<Renderer>(true)).Where(part => (1 << part.gameObject.layer & Frames) == 0).ToArray();
            RenderPipelineManager.beginCameraRendering += OnDrawing;
        }

        /// <summary>Every frame: a mode that had hidden them as well, like baseball, shows them again once this one has begun.</summary>
        public static void Tick()
        {
            if (parts == null) return;
            foreach (var part in parts)
                if (part) rest.Add(part);
        }

        public static void BringBack()
        {
            if (parts == null) return;
            parts = null;
            RenderPipelineManager.beginCameraRendering -= OnDrawing;
            foreach (var camera in without)
                if (camera) camera.cullingMask |= Frames;
            without.Clear();
            rest.BringBack();
        }

        private static void OnDrawing(ScriptableRenderContext context, Camera camera)
        {
            if ((camera.cullingMask & Frames) == 0 || camera.cameraType != CameraType.Game) return;
            camera.cullingMask &= ~Frames;
            without.Add(camera);
        }
    }
}
