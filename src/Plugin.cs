using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace Dodgeball
{
    public class Plugin : IPuckPlugin
    {
        public const string Id = "amiki.dodgeball";

        public static readonly Version Version = typeof(Plugin).Assembly.GetName().Version;

        private Harmony harmony;

        /// <summary>A file that came with the mod.</summary>
        public static string File(string folder, string name) =>
            Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location) ?? "", folder, name);

        public bool OnEnable()
        {
            try
            {
                OneCopy.TurnOffOthers();
                // With the version, so that another copy that goes off takes only its own patches with it.
                harmony = new Harmony(Id + " " + Version);
                harmony.PatchAll(typeof(Plugin).Assembly);
                People.Patch(harmony);
                Runner.Create();
                Runner.Ticked += OneCopy.Tick;
                Runner.Ticked += Wire.Tick;
                Runner.Ticked += VolleyWire.Tick;
                Runner.Ticked += People.Tick;
                if (ApplicationManager.IsDedicatedGameServer) Runner.Ticked += Stalls.Tick;
                else ClientSide.Start();
                GameModes.Register(DodgeballGameMode.ModeName, new DodgeballGameMode());
                GameModes.Register(VolleyballGameMode.ModeName, new VolleyballGameMode());
                Log.Info("enabled, version " + Version);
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
            GameModes.Unregister(VolleyballGameMode.ModeName);
            ClientSide.Stop();
            Wire.Shutdown();
            VolleyWire.Shutdown();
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
