using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Server, in every game mode: bots are not people. To the game each of them is a connected client, so
    /// the server browser showed them as players, and with enough of them nobody else could join. One that
    /// is taken away without telling Netcode, as baseball does, even kept its place for good. So where the
    /// game counts who is on it only gets those with a connection, and places left by bots are given back.
    /// </summary>
    internal static class People
    {
        private const float LookEvery = 2f;

        private static readonly MethodInfo EveryClient = AccessTools.PropertyGetter(typeof(NetworkManager), nameof(NetworkManager.ConnectedClientsList));
        private static readonly FieldInfo Manager = AccessTools.Field(typeof(NetworkManager), "ConnectionManager");
        private static readonly FieldInfo Connections = AccessTools.Field(typeof(NetworkConnectionManager), "ClientIdToTransportIdMap");

        private static readonly HashSet<ulong> empty = new HashSet<ulong>();
        private static volatile NetworkClient[] people = Array.Empty<NetworkClient>();
        private static int mainThread;
        private static float nextLook;

        /// <summary>The answer to the server browser is a lambda, which has no name to patch it by. So whatever counts in these two classes.</summary>
        public static void Patch(Harmony harmony)
        {
            mainThread = Thread.CurrentThread.ManagedThreadId;
            int patched = 0;
            try
            {
                if (EveryClient == null || !(Connections?.FieldType == typeof(Dictionary<ulong, ulong>)) || Manager == null) throw new MissingMemberException("Netcode has changed");
                foreach (var type in new[] { typeof(ServerManager), typeof(ConnectionApprovalManager) })
                foreach (var method in type.GetNestedTypes(AccessTools.all).Append(type).SelectMany(AccessTools.GetDeclaredMethods).Where(Counts).ToList())
                {
                    harmony.Patch(method, transpiler: new HarmonyMethod(typeof(People), nameof(CountPeople)));
                    patched++;
                }
            }
            catch (Exception e)
            {
                Log.Warn("bots may count as players: " + e);
            }
            if (patched < 2) Log.Warn($"bots may count as players, only {patched} places in the game count them");
        }

        private static bool Counts(MethodInfo method) =>
            !method.ContainsGenericParameters && method.GetMethodBody() != null && PatchProcessor.ReadMethodBody(method).Any(step => Equals(step.Value, EveryClient));

        private static IEnumerable<CodeInstruction> CountPeople(IEnumerable<CodeInstruction> code) =>
            code.MethodReplacer(EveryClient, AccessTools.Method(typeof(People), nameof(Connected)));

        /// <summary>Takes the place of NetworkManager.ConnectedClientsList. The server browser asks on another thread, and gets the last answer.</summary>
        private static IReadOnlyList<NetworkClient> Connected(NetworkManager net)
        {
            if (Thread.CurrentThread.ManagedThreadId == mainThread) Look(net);
            return people;
        }

        private static void Look(NetworkManager net)
        {
            var connections = (Dictionary<ulong, ulong>)Connections.GetValue(Manager.GetValue(net));
            people = net.ConnectedClientsList.Where(c => c.ClientId == NetworkManager.ServerClientId || connections.ContainsKey(c.ClientId)).ToArray();
        }

        public static void Tick()
        {
            if (Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + LookEvery;
            var net = NetworkManager.Singleton;
            if (!net || !net.IsListening || !net.IsServer || Connections == null || Manager == null)
            {
                empty.Clear();
                return;
            }
            Look(net);
            var nobody = net.ConnectedClientsList.Except(people)
                .Where(c => !c.PlayerObject && !net.SpawnManager.SpawnedObjectsList.Any(thing => thing && thing.OwnerClientId == c.ClientId))
                .Select(c => c.ClientId).ToList();
            // Twice in a row: it could be one that is just being made.
            var left = nobody.Where(empty.Contains).ToList();
            foreach (ulong id in left) net.DisconnectClient(id);
            if (left.Count > 0) Log.Info($"gave back {left.Count} places that bots had left behind, {people.Length} people are on");
            empty.Clear();
            empty.UnionWith(nobody);
        }
    }
}
