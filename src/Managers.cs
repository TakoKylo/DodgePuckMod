using System.Reflection;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>The game's managers. Their singleton base keeps the instance private.</summary>
    internal static class Managers
    {
        private static class Networked<T> where T : NetworkBehaviour
        {
            public static readonly FieldInfo Instance = AccessTools.Field(typeof(NetworkBehaviourSingleton<T>), "instance");
        }

        private static class Local<T> where T : MonoBehaviour
        {
            public static readonly FieldInfo Instance = AccessTools.Field(typeof(MonoBehaviourSingleton<T>), "instance");
        }

        public static GameModeManager GameMode => (GameModeManager)Networked<GameModeManager>.Instance.GetValue(null);
        public static GameManager Game => (GameManager)Networked<GameManager>.Instance.GetValue(null);
        public static ServerManager Server => (ServerManager)Networked<ServerManager>.Instance.GetValue(null);
        public static ChatManager Chat => (ChatManager)Networked<ChatManager>.Instance.GetValue(null);
        public static AudioManager Audio => (AudioManager)Networked<AudioManager>.Instance.GetValue(null);
        public static VoteManager Vote => (VoteManager)Networked<VoteManager>.Instance.GetValue(null);
        public static UIManager UI => (UIManager)Local<UIManager>.Instance.GetValue(null);
    }
}
