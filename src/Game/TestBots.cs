using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Bots to try the mode with when there aren't enough people. <c>/test</c> seats you, fills both teams
    /// and starts a round; <c>/bots</c> adds and removes them. The game has a /bots of its own, but only
    /// for its developers, and those bots skate straight over the centre line after the puck.
    /// </summary>
    public sealed partial class DodgeballGameMode
    {
        private const int TestTeamSize = 3;
        private const string BotsUsage = "Usage: /bots [blue|red] <count>, /bots play, /bots still or /bots clear";

        private bool botsPlay = true;
        private bool keepSeats;

        protected override void RegisterChatCommands()
        {
            base.RegisterChatCommands();
            ChatCommands.Remove("/bots");
            ChatCommands.Add(new ChatCommand(new[] { "/bots" }, "[blue|red] <count> | play | still | clear",
                "Add bots, make them play or stand still, or remove them", RunBots, PlayerPermission.Moderator, 1));
            ChatCommands.Add(new ChatCommand(new[] { "/test" }, "[players per team]",
                "Fill both teams with bots and start a round now", RunTest, PlayerPermission.Moderator));
        }

        private void RunBots(Player player, string[] args)
        {
            string what = args[0].ToLowerInvariant();
            if (what == "clear")
            {
                Tell(player, $"Removed {BotManager.Server_DespawnBots()} bots");
                return;
            }
            if (what == "stop") what = "still";
            if (what == "play" || what == "still")
            {
                botsPlay = what == "play";
                TeachBots();
                Tell(player, botsPlay ? "The bots play" : "The bots stand still");
                return;
            }

            PlayerTeam? team = what == "blue" ? PlayerTeam.Blue : what == "red" ? PlayerTeam.Red : (PlayerTeam?)null;
            int count = 1;
            string number = args.ElementAtOrDefault(team.HasValue ? 1 : 0);
            if ((number != null || !team.HasValue) && (!int.TryParse(number, out count) || count < 1))
            {
                Server_SendErrorMessage(player, BotsUsage);
                return;
            }
            int added = 0;
            while (added < count && AddBot(team ?? SmallerTeam())) added++;
            TeachBots();
            Tell(player, $"Added {added} bots" + (added < count ? ", there are no more positions" : "")
                + (GameManager.Phase == GamePhase.Play && added > 0 ? ". They are in from the next round" : ""));
        }

        private void RunTest(Player player, string[] args)
        {
            int size = TestTeamSize;
            if (args.Length > 0 && (!int.TryParse(args[0], out size) || size < 1))
            {
                ChatCommands.SendUsage(player, "/test");
                return;
            }
            if (!TakeSeat(player))
            {
                Server_SendErrorMessage(player, "There is no free position for you. Use /bots clear first");
                return;
            }
            foreach (var team in Teams)
                while (PlayerRegistry.GetPlayers().Count(p => p && p.Team == team && (p.PlayerPosition || !p.IsBot)) < size && AddBot(team)) { }
            TeachBots();

            // Straight to the line-up, without choosing positions again.
            keepSeats = true;
            StartGame(GamePhase.FaceOff);
            keepSeats = false;
            Tell(player, "Test round. /skip goes to sudden death, /time changes the clock, /bots still makes targets of the bots, /bots clear removes them");
        }

        /// <summary>Puts a player who isn't playing yet in the first free position of a team, their own if none is given.</summary>
        private bool TakeSeat(Player player, PlayerTeam? wanted = null)
        {
            if (player.PlayerPosition) return true;
            var team = wanted ?? (PlayerUtils.IsPlayingTeam(player.Team) ? player.Team : SmallerTeam());
            var seat = FreeSeats(team).FirstOrDefault();
            if (!seat) return false;
            if (player.Team != team) player.Server_SetGameState(PlayerPhase.PositionSelect, team);
            seat.Server_Claim(player);
            return true;
        }

        private static IEnumerable<PlayerPosition> FreeSeats(PlayerTeam team) =>
            PlayerRegistry.GetPlayerPositions().Where(p => p.Team == team && p.Role == PlayerRole.Attacker && !p.IsClaimed);

        private static PlayerTeam SmallerTeam() =>
            PlayerRegistry.CountPlayersByTeam(PlayerTeam.Red) < PlayerRegistry.CountPlayersByTeam(PlayerTeam.Blue) ? PlayerTeam.Red : PlayerTeam.Blue;

        private bool AddBot(PlayerTeam team)
        {
            // The game would put one in goal once the other positions are taken.
            if (!FreeSeats(team).Any()) return false;
            // Changing the game mode leaves the bots that were there without a position.
            var idle = Bots.FirstOrDefault(b => !b.PlayerPosition);
            return idle ? TakeSeat(idle, team) : BotManager.Server_SpawnBots(1, team) == 1;
        }

        private static IEnumerable<Player> Bots => PlayerRegistry.GetPlayers().Where(p => p && p.IsBot);

        private void TeachBots()
        {
            foreach (var bot in Bots)
                if (bot.TryGetComponent<BotInputDriver>(out var driver)) driver.SetBrain(new TestBotBrain(this, botsPlay));
        }

        /// <summary>
        /// A new game makes everyone choose a position again, which a bot never does, so it would sit out
        /// for good and leave its team empty.
        /// </summary>
        private Dictionary<Player, PlayerPosition> SeatsToKeep() =>
            PlayerRegistry.GetPlayers().Where(p => p && p.PlayerPosition && (p.IsBot || keepSeats)).ToDictionary(p => p, p => p.PlayerPosition);

        /// <summary>Once the last person has left there is nobody to play for.</summary>
        private static void SendBotsHome(Player left)
        {
            if (left.IsBot || PlayerRegistry.GetPlayers().Any(p => p && p != left && !p.IsBot)) return;
            Runner.NextFrame(() => BotManager.Server_DespawnBots());
        }

        private void Tell(Player player, string text) => ChatManager.Server_SendChatMessage(text, Colors.Info, player.OwnerClientId);
    }
}
