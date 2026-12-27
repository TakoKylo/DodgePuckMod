using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Dodgeball
{
    public class Plugin : IPuckPlugin
    {
        public const string Id = "amiki.dodgeball";

        private Harmony harmony;

        /// <summary>A file that came with the mod.</summary>
        public static string File(string folder, string name) =>
            Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? "", folder, name);

        public bool OnEnable()
        {
            try
            {
                harmony = new Harmony(Id);
                harmony.PatchAll(typeof(Plugin).Assembly);
                Runner.Create();
                Runner.Ticked += Wire.Tick;
                if (!ApplicationManager.IsDedicatedGameServer) ClientSide.Start();
                GameModes.Register(DodgeballGameMode.ModeName, new DodgeballGameMode());
                Log.Info("enabled, version " + typeof(Plugin).Assembly.GetName().Version);
                return true;
            }
            catch (Exception e)
            {
                Log.Error("could not start: " + e);
                OnDisable();
                return false;
            }
        }

        public bool OnDisable()
        {
            GameModes.Unregister(DodgeballGameMode.ModeName);
            ClientSide.Stop();
            Wire.Shutdown();
            Runner.Remove();
            harmony?.UnpatchSelf();
            harmony = null;
            Log.Info("disabled");
            return true;
        }
    }

    internal static class Log
    {
        public static void Info(string message) => Debug.Log("[Dodgeball] " + message);
        public static void Warn(string message) => Debug.LogWarning("[Dodgeball] " + message);
        public static void Error(string message) => Debug.LogError("[Dodgeball] " + message);
    }
}
