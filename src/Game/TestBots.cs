using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Unity.Netcode;

namespace Dodgeball
{
    /// <summary>
    /// Bots to try a mode with when there aren't enough people. <c>/test</c> seats you, fills both teams
    /// and starts a round; <c>/bots</c> adds and removes them. The game has a /bots of its own, but only
    /// for its developers, and those bots play hockey.
    /// </summary>
    public abstract partial class GymGameMode<TConfig>
    {
        private const int TestTeamSize = 3;
        private const string BotsUsage = "Usage: /bots [blue|red] <count>, /bots play, /bots still or /bots clear";
        private const int PlainJersey = 2048;       // the game's own, which both teams have

        private bool keepSeats;

        private protected bool BotsPlay { get; private set; } = true;

        /// <summary>What makes a bot play this mode, or stand still in it.</summary>
        private protected abstract BotBrain NewBrain(bool plays);

        /// <summary>What to say to whoever has started a test.</summary>
        private protected abstract string TestStarted { get; }

        /// <summary>For bots that come while others play already: when they join in, if that isn't at once.</summary>
        private protected virtual string BotsWait => "";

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
                BotsPlay = what == "play";
                TeachBots();
                Tell(player, BotsPlay ? "The bots play" : "The bots stand still");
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
            while (added < count && AddBot(team ?? Seats.SmallerTeam())) added++;
            TeachBots();
            Tell(player, $"Added {added} bots" + (added < count ? ", there are no more positions" : "")
                + (GameManager.Phase == GamePhase.Play && added > 0 ? BotsWait : ""));
        }

        private void RunTest(Player player, string[] args)
        {
            int size = TestTeamSize;
            if (args.Length > 0 && (!int.TryParse(args[0], out size) || size < 1))
            {
                ChatCommands.SendUsage(player, "/test");
                return;
            }
            if (!Seats.Take(player))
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
            Tell(player, TestStarted);
        }

        private bool AddBot(PlayerTeam team)
        {
            // The game would put one in goal once the other positions are taken.
            if (!Seats.Free(team).Any()) return false;
            // One that was there before somebody else took its position.
            var idle = Bots.FirstOrDefault(b => !b.PlayerPosition);
            if (idle) return Seats.Take(idle, team);
            if (BotManager.Server_SpawnBots(1, team) != 1) return false;
            foreach (var bot in Bots) PutOnJersey(bot);
            return true;
        }

        /// <summary>
        /// The game dresses a bot in any of its jerseys, and one that isn't made for the bot's team doesn't go on. It
        /// stays in a blue one then, also in red's team.
        /// </summary>
        private static void PutOnJersey(Player bot)
        {
            if (!(AccessTools.Field(typeof(Player), "customizationState")?.GetValue(bot) is NetworkVariable<PlayerCustomizationState> worn)) return;
            var wears = worn.Value;
            if (wears.JerseyIDBlueAttacker == PlainJersey && wears.JerseyIDRedAttacker == PlainJersey) return;
            wears.JerseyIDBlueAttacker = wears.JerseyIDRedAttacker = PlainJersey;
            worn.Value = wears;
        }

        private static IEnumerable<Player> Bots => PlayerRegistry.GetPlayers().Where(p => p && p.IsBot);

        private void TeachBots()
        {
            foreach (var bot in Bots)
                if (bot.TryGetComponent<BotInputDriver>(out var driver)) driver.SetBrain(NewBrain(BotsPlay));
        }

        /// <summary>Once the last person has left there is nobody to play for.</summary>
        private static void SendBotsHome(Player left)
        {
            if (left.IsBot || PlayerRegistry.GetPlayers().Any(p => p && p != left && !p.IsBot)) return;
            Runner.NextFrame(() => BotManager.Server_DespawnBots());
        }

        private void Tell(Player player, string text) => ChatManager.Server_SendChatMessage(text, Colors.Info, player.OwnerClientId);
    }
}
