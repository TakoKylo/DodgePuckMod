using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Unity.Netcode;

namespace Dodgeball
{
    /// <summary>
    /// Adds game modes to the game's own mode list and swaps the running one. Nothing in here knows
    /// about dodgeball: any mod that puts a mode in <c>GameModeManager.gameModeMap</c> can be switched to.
    /// </summary>
    internal static class GameModes
    {
        public const string Fallback = "public";

        // IGameMode and the manager's fields are not public.
        private static readonly FieldInfo MapField = Member(AccessTools.Field(typeof(GameModeManager), "gameModeMap"), "gameModeMap");
        private static readonly FieldInfo SelectedField = Member(AccessTools.Field(typeof(GameModeManager), "selectedGameMode"), "selectedGameMode");
        private static readonly MethodInfo SelectMethod = Member(AccessTools.Method(typeof(GameModeManager), "SelectGameMode"), "SelectGameMode");
        private static readonly MethodInfo DeselectMethod = Member(AccessTools.Method(typeof(GameModeManager), "DeselectGameMode"), "DeselectGameMode");
        private static readonly MethodInfo EnableMethod = Member(AccessTools.Method(typeof(GameModeManager), "EnableSelectedGameMode"), "EnableSelectedGameMode");
        private static readonly MethodInfo DisableMethod = Member(AccessTools.Method(typeof(GameModeManager), "DisableSelectedGameMode"), "DisableSelectedGameMode");

        private static readonly Dictionary<string, object> Ours = new Dictionary<string, object>();

        /// <summary>Whether the mode that is about to end is followed by the other one in the gym.</summary>
        public static bool StaysInGym { get; private set; }

        private static T Member<T>(T member, string name) where T : MemberInfo =>
            member ?? throw new MissingMemberException(nameof(GameModeManager), name);

        private static GameModeManager Manager => Managers.GameMode;

        private static IDictionary Map(GameModeManager manager) => (IDictionary)MapField.GetValue(manager);

        public static IEnumerable<string> Names => Manager ? Map(Manager).Keys.Cast<string>() : Enumerable.Empty<string>();

        public static bool Exists(string name) => Manager && Map(Manager).Contains(name);

        public static object Selected => Manager ? SelectedField.GetValue(Manager) : null;

        public static string Current
        {
            get
            {
                var selected = Selected;
                if (selected == null) return null;
                foreach (DictionaryEntry entry in Map(Manager))
                    if (ReferenceEquals(entry.Value, selected)) return (string)entry.Key;
                return null;
            }
        }

        public static void Register(string name, object mode)
        {
            Ours[name] = mode;
            if (!Manager) return;   // Awake has not run yet; the patch below adds it then.
            Map(Manager)[name] = mode;
            SelectIfConfigured(name);
        }

        public static void Unregister(string name)
        {
            Ours.Remove(name);
            if (!Manager) return;
            // There is nothing to switch to before a level is there. The mode must not stay selected then.
            if (Current == name && !(NetworkManager.Singleton && Switch(Fallback))) DeselectMethod.Invoke(Manager, null);
            Map(Manager).Remove(name);
        }

        /// <summary>
        /// After another copy of the mod had the same names. If the server was on that copy's mode, there is
        /// none selected now.
        /// </summary>
        public static void PutBack()
        {
            if (!Manager) return;
            PutInto(Manager);
            foreach (var name in Ours.Keys.ToList()) SelectIfConfigured(name);
        }

        private static void PutInto(GameModeManager manager)
        {
            foreach (var mode in Ours) Map(manager)[mode.Key] = mode.Value;
        }

        /// <summary>
        /// The server may have picked its mode before this mod was loaded, and not found ours. Or it found
        /// that of another copy of the mod, which is off now and no longer on the list.
        /// </summary>
        private static void SelectIfConfigured(string name)
        {
            if (Current != null || !NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) return;
            var server = Managers.Server;
            if (!server || server.ServerConfig?.gameMode != name) return;
            SelectMethod.Invoke(Manager, new object[] { name });
            if (Manager.Level) EnableMethod.Invoke(Manager, null);
        }

        /// <summary>
        /// Server: ends the running mode and starts another in the same session. In hockey and in the gym everybody is
        /// still in their position. Never call this from inside the running mode (a chat command, a vote): use
        /// <see cref="RequestSwitch"/>.
        /// </summary>
        public static bool Switch(string name)
        {
            var game = Managers.Game;
            var server = Managers.Server;
            if (!Manager || !game || !server || !NetworkManager.Singleton.IsServer || !Manager.Level || !Exists(name)) return false;

            string previous = Current;
            var last = Selected as IGymMode;
            var seats = Seats.Taken(true);
            CancelVotes();
            game.Server_StopSlowMotion();
            // Clients have to clear up as soon as a mode is over: whatever comes next may be another mod's, and find the
            // arena the way it was. From one game in the gym to the other they hear of the new one first, so there is
            // always one on for them, and the gym stays up.
            StaysInGym = last != null && name != previous && Ours.ContainsKey(name);
            try
            {
                DisableMethod.Invoke(Manager, null);
                // The next mode only sets itself up when the phase changes, and it also starts in warmup.
                game.Server_SetGameState(GamePhase.None, 0, 1, 0, 0, false);
                // The game reads the mode's name from here when it records a match.
                server.ServerConfig.gameMode = name;
                SelectMethod.Invoke(Manager, new object[] { name });
                EnableMethod.Invoke(Manager, null);
            }
            finally
            {
                if (StaysInGym) last.SayOver();
                StaysInGym = false;
            }
            if (Managers.Game.Phase == GamePhase.Warmup && HasHockeysPositions(Selected)) Seats.GiveBack(seats, !(Selected is IGymMode));
            Log.Info($"game mode changed from {previous ?? "none"} to {name}");
            return true;
        }

        /// <summary>
        /// Every mode has people choose their positions first, and here they have. In another mod's that can be a different
        /// matter, as in baseball, so there they choose.
        /// </summary>
        private static bool HasHockeysPositions(object mode) => mode is IGymMode || mode?.GetType().Assembly == typeof(GameModeManager).Assembly;

        /// <summary>
        /// A vote belongs to the mode it was started in. One to start the game that passed after a change would
        /// start it in the mode that is off by then.
        /// </summary>
        private static void CancelVotes()
        {
            foreach (var name in VoteRegistry.Votes.Select(vote => vote.Name.ToString()).Distinct().ToList()) Managers.Vote.Server_CancelVotes(name);
        }

        /// <summary>Switches at the start of the next frame, once the running mode has finished what it is doing.</summary>
        public static void RequestSwitch(string name, Action done = null) => Runner.NextFrame(() =>
        {
            if (Switch(name)) done?.Invoke();
        });

        [HarmonyPatch(typeof(GameModeManager), "RegisterGameModes")]
        private static class AddOurModes
        {
            private static void Postfix(GameModeManager __instance) => PutInto(__instance);
        }
    }
}
