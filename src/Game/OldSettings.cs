using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Dodgeball
{
    /// <summary>
    /// The game writes every setting into the server's file the first time and leaves them alone after that,
    /// so servers that started with 2.0.0 kept its 3 minute rounds. They get the length rounds have now. Once
    /// only: the settings nothing but 2.0.0 had give its files away, and they are taken out on the way.
    /// </summary>
    internal static class OldSettings
    {
        private static readonly string[] Leftovers = { "suddenDeathSeconds", "suddenDeathBackLine" };
        private const long OldRound = 180;

        private static int Round => new DodgeballConfig().phaseDurationMap[GamePhase.Play];

        /// <summary>Call it before the game reads the file.</summary>
        public static void Update(string file)
        {
            try
            {
                if (!File.Exists(file)) return;
                string updated = Updated(File.ReadAllText(file));
                if (updated == null) return;
                File.WriteAllText(file, updated);
                Log.Info($"{file} still had settings from 2.0.0. They are gone, and rounds that were {OldRound} seconds are {Round} now");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is JsonException)
            {
                // If the file itself is wrong, the game says so next.
                Log.Warn($"could not update {file}: {e.Message}");
            }
        }

        /// <summary>What the file should say, or null if it isn't one of 2.0.0's.</summary>
        internal static string Updated(string json)
        {
            var settings = JObject.Parse(json);
            if (!Leftovers.Any(settings.ContainsKey)) return null;
            foreach (var name in Leftovers) settings.Remove(name);
            if (settings["phaseDurationMap"] is JObject phases && phases["Play"] is JValue play && play.Value is long seconds && seconds == OldRound)
                phases["Play"] = Round;
            return settings.ToString(Formatting.Indented);
        }
    }
}
