using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// The mod can be on twice, once from the Workshop and once from the Plugins folder. The game runs
    /// both, and the one that started last then has the messages and the game mode. So the newest copy
    /// turns the others off for as long as the game runs, and takes back what they took.
    /// </summary>
    internal static class OneCopy
    {
        // The Plugin class of a mod that is on.
        private static readonly FieldInfo Instance = AccessTools.Field(typeof(BasePlugin<BasePluginState>), "instance");
        private static readonly HashSet<object> Handled = new HashSet<object>();

        private static float nextLook;

        /// <summary>Another copy may be turned on at any time. When the game starts that is right after this one.</summary>
        public static void Tick()
        {
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 1f;
            if (!TurnOffOthers()) return;
            GameModes.PutBack();
            Wire.ListenAgain();
            VolleyWire.ListenAgain();
        }

        /// <summary>Not the newer ones, those do the same to this one. Of two of the same version the last to start stays.</summary>
        public static bool TurnOffOthers()
        {
            bool any = false;
            IEnumerable<BasePlugin<BasePluginState>> workshop = ModManager.Mods, local = ModManager.Plugins;
            foreach (var mod in workshop.Concat(local).ToList())
            {
                var copy = Instance?.GetValue(mod);
                if (copy == null || copy.GetType().FullName != typeof(Plugin).FullName) continue;
                var assembly = copy.GetType().Assembly;
                var version = assembly.GetName().Version;
                if (assembly == typeof(Plugin).Assembly || version > Plugin.Version || !Handled.Add(copy) || !mod.Disable()) continue;
                Log.Info($"another copy of the mod was on as well and is off now: version {version} in {mod.ContentPath}");
                any = true;
            }
            return any;
        }
    }
}
