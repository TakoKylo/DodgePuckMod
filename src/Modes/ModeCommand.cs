using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace Dodgeball
{
    /// <summary><c>/mode</c>, in whichever game mode is running: moderators switch, everyone else starts a vote.</summary>
    internal static class ModeCommand
    {
        private const string Name = "/mode";
        private const string VoteName = "mode";

        private static string votingFor;

        // Single-player, and matchmade: neither can be started from a lobby.
        private static readonly string[] Hidden = { "tutorial" };
        private static readonly string[] ModeratorOnly = { "competitive" };

        [HarmonyPatch(typeof(GameModeManager), "EnableSelectedGameMode")]
        private static class AddToRunningMode
        {
            private static void Postfix()
            {
                try
                {
                    var mode = GameModes.Selected;
                    // Protected, and declared on a generic base class.
                    var router = mode == null ? null : AccessTools.Property(mode.GetType(), "ChatCommands")?.GetValue(mode) as ChatCommandRouter;
                    if (router == null) return;
                    router.Remove(Name);
                    router.Add(new ChatCommand(new[] { Name }, "[name]", "Show the game modes, or change to one", Run));
                }
                catch (Exception e)
                {
                    Log.Error("could not add /mode: " + e);
                }
            }
        }

        public static void Run(Player player, string[] args)
        {
            var chat = Managers.Chat;
            string current = GameModes.Current;
            var names = GameModes.Names.Where(n => !Hidden.Contains(n)).ToList();
            if (args.Length == 0)
            {
                chat.Server_SendChatMessage("Game modes: " + string.Join(", ", names.Select(n => n == current ? $"<b>{n}</b> (now)" : n))
                    + ". Use /mode <name> to change.", Colors.Info, player.OwnerClientId);
                return;
            }

            string wanted = args[0].ToLowerInvariant();
            if (!names.Contains(wanted))
            {
                chat.Server_SendErrorMessage($"There is no game mode called {args[0]}. Type /mode to see them.", player.OwnerClientId);
                return;
            }
            if (wanted == current)
            {
                chat.Server_SendErrorMessage($"The game mode is already {wanted}", player.OwnerClientId);
                return;
            }

            if (PlayerUtils.HasPermission(player, PlayerPermission.Moderator))
            {
                Change(wanted, PlayerUtils.GetColoredUsername(player) + " changed the game mode to " + wanted);
                return;
            }
            if (ModeratorOnly.Contains(wanted))
            {
                chat.Server_SendErrorMessage($"Only a moderator can start {wanted}", player.OwnerClientId);
                return;
            }
            Vote(player, wanted);
        }

        private static void Vote(Player player, string wanted)
        {
            var chat = Managers.Chat;
            var votes = Managers.Vote;
            VoteCastResult result;
            if (VoteRegistry.TryGetTeamVoteByName(VoteName, player.Team, out var running))
            {
                if (votingFor != wanted)
                {
                    chat.Server_SendErrorMessage($"There is already a vote to change to {votingFor}", player.OwnerClientId);
                    return;
                }
                result = votes.Server_CastVote(running.Id, player);
            }
            else
            {
                votingFor = wanted;
                result = votes.Server_StartVote(player, new VoteProposal(VoteName, "Game mode: " + wanted, "use " + Name + " " + wanted,
                    $"Change the game mode to {wanted}?", new[] { PlayerTeam.Blue, PlayerTeam.Red },
                    () => Change(wanted, "The game mode is now " + wanted), wanted));
            }
            if (result == VoteCastResult.AlreadyVoted) chat.Server_SendErrorMessage("You have already voted", player.OwnerClientId);
            else if (result != VoteCastResult.Cast) chat.Server_SendErrorMessage("Join a team to vote on the game mode", player.OwnerClientId);
        }

        private static void Change(string wanted, string announcement) => GameModes.RequestSwitch(wanted, () =>
            Managers.Chat.Server_BroadcastChatMessage(announcement, Colors.Info));
    }
}
