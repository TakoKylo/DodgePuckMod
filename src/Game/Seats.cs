using System.Collections.Generic;
using System.Linq;

namespace Dodgeball
{
    /// <summary>A game mode in the gym. They have no goalies.</summary>
    internal interface IGymMode
    {
        /// <summary>Tells the clients that it is over.</summary>
        void SayOver();
    }

    /// <summary>Server: who has which of the game's positions.</summary>
    internal static class Seats
    {
        /// <summary>The ones in the field that are still free. The gym's modes have no goalies.</summary>
        public static IEnumerable<PlayerPosition> Free(PlayerTeam team) =>
            PlayerRegistry.GetPlayerPositions().Where(p => p.Team == team && p.Role == PlayerRole.Attacker && !p.IsClaimed);

        public static PlayerTeam SmallerTeam() =>
            PlayerRegistry.CountPlayersByTeam(PlayerTeam.Red) < PlayerRegistry.CountPlayersByTeam(PlayerTeam.Blue) ? PlayerTeam.Red : PlayerTeam.Blue;

        /// <summary>Puts a player who isn't playing yet in the first free position of a team, their own if none is given.</summary>
        public static bool Take(Player player, PlayerTeam? wanted = null)
        {
            if (player.PlayerPosition) return true;
            var team = wanted ?? (PlayerUtils.IsPlayingTeam(player.Team) ? player.Team : SmallerTeam());
            var seat = Free(team).FirstOrDefault();
            if (!seat) return false;
            if (player.Team != team) player.Server_SetGameState(PlayerPhase.PositionSelect, team);
            seat.Server_Claim(player);
            return true;
        }

        /// <summary>
        /// A new game makes everyone choose a position again. A bot never does, so it would sit out for good and
        /// leave its team empty. Nor should people have to when it is the game that has changed.
        /// </summary>
        public static Dictionary<Player, PlayerPosition> Taken(bool byPeople) =>
            PlayerRegistry.GetPlayers().Where(p => p && p.PlayerPosition && (p.IsBot || byPeople)).ToDictionary(p => p, p => p.PlayerPosition);

        /// <summary>In the same frame, so that nobody gets to see the screen for choosing one.</summary>
        public static void GiveBack(Dictionary<Player, PlayerPosition> seats, bool goalies)
        {
            foreach (var seat in seats)
            {
                // Baseball has some positions of its own, for its outfield. Those are gone with it.
                if (!seat.Key || seat.Key.PlayerPosition || !seat.Value || !seat.Value.IsSpawned || seat.Key.Team != seat.Value.Team) continue;
                if (seat.Value.Role == PlayerRole.Goalie && !goalies) continue;
                if (!seat.Value.IsClaimed) seat.Value.Server_Claim(seat.Key);
            }
            // Whoever had one of those, or was the goalie, gets what is left over.
            foreach (var player in seats.Keys)
                if (player && !player.PlayerPosition && PlayerUtils.IsPlayingTeam(player.Team)) Take(player);
        }
    }
}
