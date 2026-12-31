using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Dodgeball
{
    internal enum VolleyNews : byte
    {
        /// <summary>A point for Team: Subject hit it, after a touch by Other.</summary>
        Winner,
        /// <summary>The same, straight from the serve.</summary>
        Ace,
        /// <summary>A point for Team: the ball came down on the other side, where Subject had it last.</summary>
        Dropped,
        /// <summary>A point for Team: the others had one touch too many, the last by Subject.</summary>
        TooMany,
        /// <summary>The point is played again.</summary>
        Again,
        /// <summary>A point for Team, because Subject's ball was out: at the ceiling, at the back wall of the others, or at two walls.</summary>
        Ceiling,
        BackWall,
        TwoWalls,
        /// <summary>A point for Team: Subject had the serve before it was as low as the net.</summary>
        ServeTouched,
        /// <summary>A point for Team: Subject took too long to serve.</summary>
        Late,
    }

    /// <summary>Players are named by the network id of their Player object, as in <see cref="GameEvent"/>.</summary>
    internal struct VolleyEvent
    {
        public VolleyNews What;
        public PlayerTeam Team;
        public ulong Subject;
        public ulong Other;
        public Vector3 Where;
    }

    /// <summary>What a client needs to show volleyball.</summary>
    internal sealed class VolleyState
    {
        public bool Active;
        public VolleyCourt Court;

        /// <summary>Whose serve the ball is waiting for, and who should hit it. Nobody's during a rally.</summary>
        public PlayerTeam Serves;
        public ulong Server;

        /// <summary>Which team's touches are counted, and how many it has had.</summary>
        public PlayerTeam Side;
        public int Touches;

        /// <summary>The touches of both teams since the serve.</summary>
        public int Rally;

        /// <summary>What the ball has met since the last touch, so that everybody sees when it is going to be out.</summary>
        public Course Course;

        /// <summary>One of the teams wins the game with the next point.</summary>
        public bool MatchPoint;
    }

    /// <summary>
    /// Volleyball's own messages, next to dodgeball's in <see cref="Wire"/>. Versions of the mod before 2.5.0 don't
    /// know them. They say no hello here, so they get the news as chat, like clients without the mod.
    /// </summary>
    internal static class VolleyWire
    {
        private const string HelloMessage = "Volleyball.Hello";
        private const string StateMessage = "Volleyball.State";
        private const string EventMessage = "Volleyball.Event";
        private const byte Version = 1;

        private static readonly HashSet<ulong> Listeners = new HashSet<ulong>();
        private static CustomMessagingManager registeredWith;
        private static bool saidHello;

        public static VolleyState State { get; private set; } = new VolleyState();

        public static event Action StateChanged;
        public static event Action<VolleyEvent> Happened;

        private static NetworkManager Net => NetworkManager.Singleton;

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
            if (!Net || !Net.IsServer) Apply(new VolleyState());
        }

        private static void Apply(VolleyState state)
        {
            State = state;
            StateChanged?.Invoke();
        }

        // ---- server ----

        public static void Publish(VolleyState state)
        {
            Apply(state);
            SendState(Reachable());
        }

        public static void Publish(VolleyEvent happening)
        {
            Happened?.Invoke(happening);
            var clients = Reachable();
            if (clients.Count == 0) return;
            using var writer = new FastBufferWriter(32, Allocator.Temp);
            writer.WriteValueSafe((byte)happening.What);
            writer.WriteValueSafe((byte)happening.Team);
            writer.WriteValueSafe(happening.Subject);
            writer.WriteValueSafe(happening.Other);
            writer.WriteValueSafe(happening.Where);
            registeredWith.SendNamedMessage(EventMessage, clients, writer);
        }

        /// <summary>Connected clients that don't know of volleyball.</summary>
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
            using var writer = new FastBufferWriter(64, Allocator.Temp);
            var court = State.Court;
            writer.WriteValueSafe(State.Active);
            foreach (float size in new[] { court.HalfWidth, court.HalfLength, court.NetHeight, court.BallRadius, court.Fall, court.Drag, court.Bounce }) writer.WriteValueSafe(size);
            writer.WriteValueSafe((byte)court.Touches);
            writer.WriteValueSafe(court.ShowsLanding);
            writer.WriteValueSafe(court.CeilingIsOut);
            writer.WriteValueSafe(court.BackWallIsOut);
            writer.WriteValueSafe((byte)State.Serves);
            writer.WriteValueSafe(State.Server);
            writer.WriteValueSafe((byte)State.Side);
            writer.WriteValueSafe((byte)State.Touches);
            writer.WriteValueSafe((ushort)State.Rally);
            writer.WriteValueSafe(State.MatchPoint);
            writer.WriteValueSafe((byte)State.Course.By);
            writer.WriteValueSafe(State.Course.Serve);
            writer.WriteValueSafe(State.Course.Walls);
            writer.WriteValueSafe(State.Course.OffBack);
            registeredWith.SendNamedMessage(StateMessage, clients, writer);
        }

        private static void OnHello(ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out byte version);
            if (version != Version)
            {
                Log.Warn($"client {sender} has another version of volleyball (speaks {version}, this server {Version}); it gets the news as chat");
                return;
            }
            Listeners.Add(sender);
            SendState(new[] { sender });
        }

        // ---- client ----

        private static void OnState(ulong sender, FastBufferReader reader)
        {
            var state = new VolleyState();
            reader.ReadValueSafe(out state.Active);
            reader.ReadValueSafe(out state.Court.HalfWidth);
            reader.ReadValueSafe(out state.Court.HalfLength);
            reader.ReadValueSafe(out state.Court.NetHeight);
            reader.ReadValueSafe(out state.Court.BallRadius);
            reader.ReadValueSafe(out state.Court.Fall);
            reader.ReadValueSafe(out state.Court.Drag);
            reader.ReadValueSafe(out state.Court.Bounce);
            reader.ReadValueSafe(out byte most);
            reader.ReadValueSafe(out state.Court.ShowsLanding);
            reader.ReadValueSafe(out state.Court.CeilingIsOut);
            reader.ReadValueSafe(out state.Court.BackWallIsOut);
            reader.ReadValueSafe(out byte serves);
            reader.ReadValueSafe(out state.Server);
            reader.ReadValueSafe(out byte side);
            reader.ReadValueSafe(out byte touches);
            reader.ReadValueSafe(out ushort rally);
            reader.ReadValueSafe(out state.MatchPoint);
            reader.ReadValueSafe(out byte by);
            reader.ReadValueSafe(out state.Course.Serve);
            reader.ReadValueSafe(out state.Course.Walls);
            reader.ReadValueSafe(out state.Course.OffBack);
            state.Course.By = (PlayerTeam)by;
            state.Court.Touches = most;
            state.Serves = (PlayerTeam)serves;
            state.Side = (PlayerTeam)side;
            state.Touches = touches;
            state.Rally = rally;
            Apply(state);
        }

        private static void OnEvent(ulong sender, FastBufferReader reader)
        {
            var happening = new VolleyEvent();
            reader.ReadValueSafe(out byte what);
            reader.ReadValueSafe(out byte team);
            reader.ReadValueSafe(out happening.Subject);
            reader.ReadValueSafe(out happening.Other);
            reader.ReadValueSafe(out happening.Where);
            happening.What = (VolleyNews)what;
            happening.Team = (PlayerTeam)team;
            Happened?.Invoke(happening);
        }
    }
}
