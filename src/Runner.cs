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
            for (int left = queued.Count; left > 0; left--) Guard(queued.Dequeue());
            if (Ticked == null) return;
            foreach (Action tick in Ticked.GetInvocationList()) Guard(tick);
        }

        private static void Guard(Action action)
        {
            try { action(); }
            catch (Exception e) { Log.Error(e.ToString()); }
        }
    }
}
