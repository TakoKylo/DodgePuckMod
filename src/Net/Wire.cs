using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Dodgeball
{
    internal enum Happening : byte
    {
        /// <summary>Subject was put out by a ball Other threw.</summary>
        Hit,
        /// <summary>A ball hit Subject and it didn't count (warmup, own ball, just revived).</summary>
        HarmlessHit,
        CrossedCentre,
        CrossedBackLine,
        /// <summary>Subject is back in, thanks to a goal by Other.</summary>
        Revived,
        RoundWon,
        RoundDrawn,
        SuddenDeath,
        CrossedSideLine,
        /// <summary>Sudden death: the second step, everything goes in to the circle.</summary>
        SidesClosing,
        /// <summary>Subject is out: Other tipped their shot into Other's own net.</summary>
        TippedIn,
        /// <summary>Sudden death, when only the centre circle is left.</summary>
        LeftCircle,
        /// <summary>Sudden death: the closing line went over Subject, not the other way round.</summary>
        CaughtByZone,
    }

    /// <summary>Players are named by the network id of their Player object; 0 is nobody. Bots share a client id, so that won't do.</summary>
    internal struct GameEvent
    {
        public Happening What;
        public ulong Subject;
        public ulong Other;
        public PlayerTeam Team;
        public Vector3 Where;
        /// <summary>For a hit: where on Subject, and what the ball had come off, Via being the player if it was one.</summary>
        public BodyPart Part;
        public Bounce Off;
        public ulong Via;
    }

    /// <summary>What a client needs to draw the mode. Out lists each player in the order they come back.</summary>
    internal sealed class SharedState
    {
        public bool Active;
        public Court Court;
        public ulong[] Out = Array.Empty<ulong>();
        /// <summary>When sudden death started, on <see cref="Wire.Now"/>'s clock, or 0.</summary>
        public double ClosingSince;

        /// <summary>What is in play at this moment.</summary>
        public Area AreaNow(bool suddenDeath) => Court.AreaAt(suddenDeath && ClosingSince > 0 ? (float)(Wire.Now - ClosingSince) : 0f);
    }

    /// <summary>
    /// The mod's own messages. A client with the mod says hello; the server only sends to those, and
    /// sends everyone else the same news as chat (see <see cref="WithoutMod"/>).
    /// </summary>
    internal static class Wire
    {
        private const string HelloMessage = "Dodgeball.Hello";
        private const string StateMessage = "Dodgeball.State";
        private const string EventMessage = "Dodgeball.Event";
        private const byte Version = 4;
        private const int MaxPlayers = 64;

        private static readonly HashSet<ulong> Listeners = new HashSet<ulong>();
        private static CustomMessagingManager registeredWith;
        private static bool saidHello;

        public static SharedState State { get; private set; } = new SharedState();

        public static event Action StateChanged;
        public static event Action<GameEvent> Happened;

        private static NetworkManager Net => NetworkManager.Singleton;

        /// <summary>The server's time in seconds, which clients know as well.</summary>
        public static double Now => Net ? Net.ServerTime.Time : 0;

        public static void Tick()
        {
            if (!Net || !Net.IsListening || Net.CustomMessagingManager == null)
            {
                if (registeredWith != null) Reset();
                return;
            }
            if (registeredWith != Net.CustomMessagingManager)
            {
                Reset();
                registeredWith = Net.CustomMessagingManager;
                Listen();
            }
            if (!Net.IsServer && Net.IsConnectedClient && !saidHello)
            {
                saidHello = true;
                using var writer = new FastBufferWriter(1, Allocator.Temp);
                writer.WriteValueSafe(Version);
                registeredWith.SendNamedMessage(HelloMessage, NetworkManager.ServerClientId, writer);
            }
        }

        private static void Listen()
        {
            if (Net.IsServer) registeredWith.RegisterNamedMessageHandler(HelloMessage, OnHello);
            else
            {
                registeredWith.RegisterNamedMessageHandler(StateMessage, OnState);
                registeredWith.RegisterNamedMessageHandler(EventMessage, OnEvent);
            }
        }

        /// <summary>After another copy of the mod had the messages. The server answers a hello with the state.</summary>
        public static void ListenAgain()
        {
            if (registeredWith == null || !Net || Net.CustomMessagingManager != registeredWith) return;
            Listen();
            saidHello = false;
        }

        public static void Shutdown()
        {
            if (registeredWith != null && Net && Net.CustomMessagingManager == registeredWith)
                foreach (var name in new[] { HelloMessage, StateMessage, EventMessage })
                    registeredWith.UnregisterNamedMessageHandler(name);
            Reset();
            StateChanged = null;
            Happened = null;
        }

        private static void Reset()
        {
            registeredWith = null;
            saidHello = false;
            Listeners.Clear();
            // On a server the running mode owns the state, and may have set it before the first tick.
            if (!Net || !Net.IsServer) Apply(new SharedState());
        }

        private static void Apply(SharedState state)
        {
            State = state;
            StateChanged?.Invoke();
        }

        // ---- server ----

        public static void Publish(SharedState state)
        {
            Apply(state);
            SendState(Reachable());
        }

        public static void Publish(GameEvent happening)
        {
            Happened?.Invoke(happening);
            var clients = Reachable();
            if (clients.Count == 0) return;
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            writer.WriteValueSafe((byte)happening.What);
            writer.WriteValueSafe(happening.Subject);
            writer.WriteValueSafe(happening.Other);
            writer.WriteValueSafe((byte)happening.Team);
            writer.WriteValueSafe(happening.Where);
            writer.WriteValueSafe((byte)happening.Part);
            writer.WriteValueSafe((byte)happening.Off);
            writer.WriteValueSafe(happening.Via);
            registeredWith.SendNamedMessage(EventMessage, clients, writer);
        }

        /// <summary>Connected clients that don't have the mod.</summary>
        public static ulong[] WithoutMod() => Net && Net.IsServer
            ? Net.ConnectedClientsIds.Where(id => id != NetworkManager.ServerClientId && !Listeners.Contains(id)).ToArray()
            : Array.Empty<ulong>();

        private static List<ulong> Reachable()
        {
            if (registeredWith == null || !Net) return new List<ulong>();
            Listeners.IntersectWith(Net.ConnectedClientsIds);
            return Listeners.ToList();
        }

        private static void SendState(IReadOnlyList<ulong> clients)
        {
            if (clients.Count == 0) return;
            using var writer = new FastBufferWriter(48 + MaxPlayers * sizeof(ulong), Allocator.Temp);
            var court = State.Court;
            writer.WriteValueSafe(State.Active);
            writer.WriteValueSafe(court.BackLine);
            writer.WriteValueSafe(court.BallRadius);
            writer.WriteValueSafe(court.MinimumHitSpeed);
            writer.WriteValueSafe(court.DottedSeconds);
            writer.WriteValueSafe(court.HoldSeconds);
            writer.WriteValueSafe(court.CircleSeconds);
            writer.WriteValueSafe(State.ClosingSince);
            byte count = (byte)Mathf.Min(State.Out.Length, MaxPlayers);
            writer.WriteValueSafe(count);
            for (int i = 0; i < count; i++) writer.WriteValueSafe(State.Out[i]);
            registeredWith.SendNamedMessage(StateMessage, clients, writer);
        }

        private static void OnHello(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte version);
            if (version != Version)
            {
                Log.Warn($"client {sender} has another version of the mod (speaks {version}, this server {Version}); it gets the news as chat");
                return;
            }
            Listeners.Add(sender);
            SendState(new[] { sender });
        }

        // ---- client ----

        private static void OnState(ulong sender, FastBufferReader reader)
        {
            var state = new SharedState();
            reader.ReadValueSafe(out state.Active);
            reader.ReadValueSafe(out state.Court.BackLine);
            reader.ReadValueSafe(out state.Court.BallRadius);
            reader.ReadValueSafe(out state.Court.MinimumHitSpeed);
            reader.ReadValueSafe(out state.Court.DottedSeconds);
            reader.ReadValueSafe(out state.Court.HoldSeconds);
            reader.ReadValueSafe(out state.Court.CircleSeconds);
            reader.ReadValueSafe(out state.ClosingSince);
            reader.ReadValueSafe(out byte count);
            state.Out = new ulong[count];
            for (int i = 0; i < count; i++) reader.ReadValueSafe(out state.Out[i]);
            Apply(state);
        }

        private static void OnEvent(ulong sender, FastBufferReader reader)
        {
            var happening = new GameEvent();
            reader.ReadValueSafe(out byte what);
            reader.ReadValueSafe(out happening.Subject);
            reader.ReadValueSafe(out happening.Other);
            reader.ReadValueSafe(out byte team);
            reader.ReadValueSafe(out happening.Where);
            reader.ReadValueSafe(out byte part);
            reader.ReadValueSafe(out byte off);
            reader.ReadValueSafe(out happening.Via);
            happening.What = (Happening)what;
            happening.Team = (PlayerTeam)team;
            happening.Part = (BodyPart)part;
            happening.Off = (Bounce)off;
            Happened?.Invoke(happening);
        }
    }
}
