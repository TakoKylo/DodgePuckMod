using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>The mod's one object in the scene: work for the next frame, and the per-frame updates.</summary>
    internal sealed class Runner : MonoBehaviour
    {
        private static Runner instance;
        private readonly Queue<Action> queued = new Queue<Action>();

        public static event Action Ticked;

        /// <summary>At the end of the frame, once everything in it has moved.</summary>
        public static event Action LateTicked;

        public static void Create()
        {
            if (instance) return;
            var host = new GameObject("Dodgeball") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(host);
            instance = host.AddComponent<Runner>();
        }

        public static void Remove()
        {
            Ticked = null;
            LateTicked = null;
            if (instance) Destroy(instance.gameObject);
            instance = null;
        }

        public static void NextFrame(Action action)
        {
            if (instance) instance.queued.Enqueue(action);
        }

        public static Coroutine Run(System.Collections.IEnumerator routine) => instance ? instance.StartCoroutine(routine) : null;

        private void Update()
        {
            // Only what was queued before this frame: an action may queue another.
            Stalls.Ours.Start();
            for (int left = queued.Count; left > 0; left--) Guard(queued.Dequeue());
            Tell(Ticked);
            Stalls.Ours.Stop();
        }

        private void LateUpdate() => Tell(LateTicked);

        private static void Tell(Action ticked)
        {
            if (ticked == null) return;
            foreach (Action tick in ticked.GetInvocationList()) Guard(tick);
        }

        private static void Guard(Action action)
        {
            try { action(); }
            catch (Exception e) { Log.Error(e.ToString()); }
        }
    }
}
