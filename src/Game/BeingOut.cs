using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Being out. You go down, and a moment later you are off the court and watching your team, with the
    /// game's spectator camera that <see cref="TeamCamera"/> steers. When your team brings you back you
    /// are put down somewhere safe on your own half.
    /// </summary>
    public sealed partial class DodgeballGameMode
    {
        // In the order they went out, which is the order they come back in.
        private readonly Dictionary<PlayerTeam, List<Player>> waiting = Teams.ToDictionary(t => t, t => new List<Player>());
        private readonly Dictionary<Player, float> leavesFloorAt = new Dictionary<Player, float>();
        private readonly Dictionary<Player, float> protectedUntil = new Dictionary<Player, float>();

        internal IEnumerable<Player> WaitingFor(PlayerTeam team) => waiting[team];
        internal bool IsOut(Player player) => waiting.TryGetValue(player.Team, out var queue) && queue.Contains(player);
        private bool IsStanding(Player player) => player.Phase == PlayerPhase.Play && player.IsCharacterSpawned && !IsOut(player);
        internal int Standing(PlayerTeam team) => PlayerRegistry.GetPlayersByTeam(team).Count(IsStanding);
        private bool IsProtected(Player player) => protectedUntil.TryGetValue(player, out float until) && Time.time < until;

        private void PutOut(Player player, Vector3 push)
        {
            waiting[player.Team].Add(player);
            leavesFloorAt[player] = Time.time + Mathf.Max(0f, Config.spectateAfterSeconds);
            Knockdown.Put(player.PlayerBody, push);
            stateDirty = true;
            roundCheckDue = true;
        }

        /// <summary>Someone who joins, or steps back in, during a round waits like anyone who is out.</summary>
        private void WaitFromNow(Player player)
        {
            player.Server_CancelDelayedGameState();
            if (!IsOut(player))
            {
                waiting[player.Team].Add(player);
                stateDirty = true;
                ChatManager.Server_SendChatMessage(InSuddenDeath
                    ? "You're in from the next round."
                    : "The round has started. You're in when your team scores a goal, or from the next round.", Colors.Game, player.OwnerClientId);
            }
            LetWatch(player);
        }

        private void StopWaiting(Player player)
        {
            foreach (var team in Teams) waiting[team].Remove(player);
            leavesFloorAt.Remove(player);
            stateDirty = true;
            roundCheckDue = true;
        }

        private void ForgetWhoIsOut()
        {
            foreach (var team in Teams) waiting[team].Clear();
            leavesFloorAt.Clear();
            protectedUntil.Clear();
        }

        /// <summary>Takes whoever has been down long enough off the court.</summary>
        private void ClearFloor()
        {
            if (leavesFloorAt.Count == 0) return;
            foreach (var player in leavesFloorAt.Where(entry => Time.time >= entry.Value).Select(entry => entry.Key).ToList())
            {
                bool waits = player && IsOut(player);
                // Nobody left to watch: the round is over, and they stay down until the next.
                if (waits && Standing(player.Team) == 0) continue;
                leavesFloorAt.Remove(player);
                if (waits) LetWatch(player);
            }
        }

        private static void LetWatch(Player player)
        {
            // A bot has no use for a camera, and it would be the server's to run.
            if (player.IsBot)
            {
                if (player.IsCharacterSpawned) player.Server_DespawnCharacter();
            }
            else if (player.Phase != PlayerPhase.Spectate) player.Server_SetGameState(PlayerPhase.Spectate);
        }

        protected override void HandlePlayerPhaseChanged(Player player, PlayerPhase oldPhase, PlayerPhase newPhase)
        {
            // The base knows one place for each: the middle of the rink to watch from, and the line-up to play from.
            if (newPhase == PlayerPhase.Spectate && PlayerUtils.IsPlayingTeam(player.Team)) SpawnCamera(player);
            else if (newPhase == PlayerPhase.Play && GameManager.Phase == GamePhase.Play) SpawnSafely(player);
            else base.HandlePlayerPhaseChanged(player, oldPhase, newPhase);
        }

        /// <summary>Behind and above where they went down, looking at the other team. This takes their body away.</summary>
        private void SpawnCamera(Player player)
        {
            var body = player.PlayerBody;
            var towards = Vector3.back * Court.Side(player.Team);
            var from = body ? body.transform.position : Arena.ToWorld(towards * -(court.BackLine / 2f));
            from.y = Arena.FloorY;
            var at = from - towards * 4f + Vector3.up * 3f;
            player.Server_SpawnSpectatorCamera(at, Quaternion.LookRotation(from + towards * 4f + Vector3.up - at));
        }

        private void SpawnSafely(Player player)
        {
            var start = player.PlayerPosition.transform;
            player.Server_SpawnCharacter(SafePlace.Find(player, start.position, AreaNow), start.rotation, player.Role);
        }

        private Player ReviveNext(PlayerTeam team)
        {
            var queue = waiting[team];
            while (queue.Count > 0)
            {
                var player = queue[0];
                queue.RemoveAt(0);
                stateDirty = true;
                if (!player || !CanPlayerEnterPhase(player, PlayerPhase.Play)) continue;    // gave up their position

                leavesFloorAt.Remove(player);
                protectedUntil[player] = Time.time + Config.reviveProtection;
                if (player.Phase == PlayerPhase.Play) SpawnSafely(player);      // a bot, or still on the floor
                else player.Server_SetGameState(PlayerPhase.Play);
                return player;
            }
            return null;
        }
    }
}
