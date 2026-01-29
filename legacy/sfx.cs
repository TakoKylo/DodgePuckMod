using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Unity.Collections; // Allocator.Temp
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Networking;

public class DodgeBallSounds
{
    private static DodgeBallSounds Instance;
    private Harmony harmony;
    
    // Log throttling to prevent spam
    private static Dictionary<string, float> lastLogTimes = new Dictionary<string, float>();

    // ====== Messaging ======
    internal const string MsgPlay    = "DodgeBall_Play";    // legacy (filename)
    internal const string MsgPlayV2  = "DodgeBall_Play2";   // new (type + seed)
    internal const string MsgPing    = "DodgeBall_Ping";
    internal const string MsgPong    = "DodgeBall_Pong";
    
    // Throttled logging - only logs once per second for the same message
    private static void LogThrottled(string message)
    {
        float currentTime = Time.realtimeSinceStartup;
        if (lastLogTimes.TryGetValue(message, out float lastTime))
        {
            if (currentTime - lastTime < 1.0f) return; // Skip if logged within last second
        }
        lastLogTimes[message] = currentTime;
        Debug.Log(message);
    }

    private static bool handlerRegistered;
    private static CustomMessagingManager registeredCmm; // CMM instance we actually registered on
    private static bool serverHasMod;                    // set true on client when we receive PONG

    internal static bool IsServer =>
        NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;

    private static bool CanRegister =>
        NetworkManager.Singleton != null &&
        NetworkManager.Singleton.CustomMessagingManager != null;

    // ====== Library / Paths ======
    internal static string SoundsPath;                 // chosen primary dir (mainly for logs)
    internal static string[] SoundSearchPaths = Array.Empty<string>(); // where we actually look for files
    internal static readonly Dictionary<SoundType, List<string>> Library = new();

    private const string BOARD_FAST = "hockey-puck-hits-board-";
    private const string GLASS_FAST = "hockey-puck-hits-glass-";
    private const string GLASS_SLOW = "hockey-puck-hits-glass-slow-";
    private const string ICE_ANY    = "hockey-puck-hits-ice-";
    private const string SHOT_FAST  = "hockey-shot-";
    private const string SHOT_SLOW  = "hockey-shot-slow-";
    private const string STICK_HAND = "hockey-puck-stick-handling-";

    // ====== Lifecycle ======
    public void Enable()
    {
        try
        {
            Instance = this;

            SetupSoundPathsAndLibrary();

            harmony = new Harmony("dodgeball.sounds");
            harmony.PatchAll();
            Debug.Log("[DodgeBallSounds] Harmony patches applied.");

            TryRegisterHandler("Enable");
            CoroutineHost.Start(WaitForNetworkManagerAndRegister());

            Debug.Log($"[DodgeBallSounds] Enabled. Library: {string.Join(", ", Library.Select(p => $"{p.Key}:{p.Value.Count}"))}");
        }
        catch (Exception ex)
        {
            Debug.LogError("[DodgeBallSounds] Enable error: " + ex);
        }
    }

    public void Disable()
    {
        try
        {
            UnhookNetworkCallbacks();
            if (handlerRegistered && CanRegister)
            {
                var cmm = NetworkManager.Singleton.CustomMessagingManager;
                cmm.UnregisterNamedMessageHandler(MsgPlay);
                cmm.UnregisterNamedMessageHandler(MsgPlayV2);
                cmm.UnregisterNamedMessageHandler(MsgPing);
                cmm.UnregisterNamedMessageHandler(MsgPong);
                Debug.Log("[DodgeBallSounds] Unregistered CustomMessaging handlers.");
            }
        }
        catch { }

        handlerRegistered = false;
        registeredCmm = null;
        serverHasMod = false;

        try
        {
            harmony?.UnpatchSelf();
        }
        catch (Exception ex)
        {
            Debug.LogError("[DodgeBallSounds] Unpatch error: " + ex);
        }

        Debug.Log("[DodgeBallSounds] Disabled.");
    }

    // ====== Networking bootstrap ======
    private void TryRegisterHandler(string reason = "unknown")
    {
        if (!CanRegister) return;

        var cmm = NetworkManager.Singleton.CustomMessagingManager;

        if (registeredCmm != cmm)
        {
            if (handlerRegistered && registeredCmm != null)
                Debug.Log("[DodgeBallSounds] CustomMessagingManager changed; re-registering handlers.");
            handlerRegistered = false;
            registeredCmm = cmm;
        }

        if (handlerRegistered) return;

        cmm.RegisterNamedMessageHandler(MsgPlay,   OnPlayMessage);
        cmm.RegisterNamedMessageHandler(MsgPlayV2, OnPlayMessageV2);

        cmm.RegisterNamedMessageHandler(MsgPing, (sender, reader) =>
        {
            if (!IsServer) return;
            using (var w = new FastBufferWriter(4, Allocator.Temp))
                cmm.SendNamedMessage(MsgPong, sender, w);
            LogThrottled("[DodgeBallSounds] PING received -> PONG sent.");
        });

        cmm.RegisterNamedMessageHandler(MsgPong, (sender, reader) =>
        {
            if (IsServer) return;
            serverHasMod = true;
            LogThrottled("[DodgeBallSounds] PONG received (server has DodgeBallSounds).");
        });

        handlerRegistered = true;

        string side = Application.isBatchMode
            ? (IsServer ? "(server/headless)" : "(headless)")
            : (IsServer ? "(host)" : "(client)");
        LogThrottled($"[DodgeBallSounds] Registered CustomMessaging handlers {side}. Reason: {reason}");
    }

    private IEnumerator WaitForNetworkManagerAndRegister()
    {
        float start = Time.realtimeSinceStartup;
        while (!CanRegister)
        {
            if (Time.realtimeSinceStartup - start > 300f)
            {
                Debug.LogWarning("[DodgeBallSounds] WaitForNetworkManager timed out; handlers not registered.");
                yield break;
            }
            yield return null;
        }
        TryRegisterHandler("WaitForNetworkManagerAndRegister");
        HookNetworkCallbacks();
    }

    private void HookNetworkCallbacks()
    {
        if (NetworkManager.Singleton == null) return;

        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        NetworkManager.Singleton.OnServerStarted           -= OnServerStarted;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnServerStarted           += OnServerStarted;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
    }

    private void UnhookNetworkCallbacks()
    {
        if (NetworkManager.Singleton == null) return;

        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        NetworkManager.Singleton.OnServerStarted           -= OnServerStarted;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!IsServer &&
            NetworkManager.Singleton != null &&
            clientId == NetworkManager.Singleton.LocalClientId)
        {
            LogThrottled("[DodgeBallSounds] Local client connected; ensuring handler is registered.");
            TryRegisterHandler("OnClientConnected(local)");
            SendPingToServer("OnClientConnected(local)");
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (!IsServer &&
            NetworkManager.Singleton != null &&
            clientId == NetworkManager.Singleton.LocalClientId)
        {
            handlerRegistered = false;
            registeredCmm = null;
            serverHasMod = false;
            LogThrottled("[DodgeBallSounds] Local client disconnected; cleared handler state.");
        }
    }

    private void OnServerStarted()
    {
        LogThrottled("[DodgeBallSounds] Server started; ensuring handlers are registered.");
        TryRegisterHandler("OnServerStarted");
    }

    private void SendPingToServer(string reason)
    {
        if (IsServer || NetworkManager.Singleton == null || !CanRegister) return;
        var cmm = NetworkManager.Singleton.CustomMessagingManager;
        using (var writer = new FastBufferWriter(4, Allocator.Temp))
        {
            cmm.SendNamedMessage(MsgPing, NetworkManager.ServerClientId, writer);
        }
        LogThrottled($"[DodgeBallSounds] Sent PING to server ({reason}).");
    }

    // ====== Path resolution + Library (A) ======
    private static IEnumerable<string> AudioFilesIn(string dir)
    {
        if (!Directory.Exists(dir)) yield break;
        foreach (var p in Directory.EnumerateFiles(dir, "*.*", SearchOption.TopDirectoryOnly))
        {
            var ext = Path.GetExtension(p).ToLowerInvariant();
            if (ext == ".wav" || ext == ".ogg" || ext == ".mp3") yield return p;
        }
    }

    private static bool ContainsIgnoreCase(string haystack, string needle)
        => haystack != null && needle != null && haystack.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;

    private void SetupSoundPathsAndLibrary()
    {
        var asmDir     = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".";
        var pluginDir  = Path.Combine(asmDir, "StreamingAssets", "sounds");
        var rootDir    = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "StreamingAssets", "sounds"));

        bool pluginHas  = AudioFilesIn(pluginDir).Any();
        bool rootHas    = AudioFilesIn(rootDir).Any();

        SoundsPath = (rootHas && !pluginHas) ? rootDir : pluginDir;
        Directory.CreateDirectory(SoundsPath);

        SoundSearchPaths = new[] { pluginDir, rootDir }
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        Debug.Log($"[DodgeBallSounds] Sounds dir choice: plugin='{pluginDir}' hasFiles={pluginHas}, root='{rootDir}' hasFiles={rootHas}. Using primary: {SoundsPath}");

        BuildLibrary(pluginDir, rootDir);
    }

    private void BuildLibrary(string pluginDir, string rootDir)
    {
        Library.Clear();

        var names = AudioFilesIn(pluginDir)
            .Concat(AudioFilesIn(rootDir))
            .Select(Path.GetFileName)
            .Where(n => !string.IsNullOrEmpty(n))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        // Just add all sound files found (dodgeball sound.mp3 and Dodgeball Hit.mp3)
        Library[SoundType.PuckHitBoards] = names
            .Where(n => n.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ||
                       n.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ||
                       n.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase))
            .ToList();

        Debug.Log("[DodgeBallSounds] Library built. Counts: " +
                  string.Join(", ", Library.Select(kv => $"{kv.Key}:{kv.Value.Count}")));
    }

    // ====== Networking (legacy filename) ======
    private void OnPlayMessage(ulong sender, FastBufferReader reader)
    {
        reader.ReadValueSafe(out string filename);
        reader.ReadValueSafe(out Vector3 position);
        reader.ReadValueSafe(out float volume);

        //Debug.Log($"[DodgeBallSounds] OnPlayMessage (legacy) {filename} vol={volume:F2} pos={position}");
        if (Application.isBatchMode) return;
        
        // Check if hit sounds are enabled in client config
        var config = DodgePuckConfigManager.LoadClientConfig();
        if (!config.EnableHitSounds) return;
        
        // Apply volume multiplier from config
        volume *= config.HitSoundVolume;
        
        SoundRuntime.PlayClip(filename, position, volume);
    }

    // ====== Networking (B: type + seed) ======
    private void OnPlayMessageV2(ulong sender, FastBufferReader reader)
    {
        reader.ReadValueSafe(out int typeInt);
        reader.ReadValueSafe(out int seed);
        reader.ReadValueSafe(out Vector3 position);
        reader.ReadValueSafe(out float volume);

        if (Application.isBatchMode) return;
        
        // Check if hit sounds are enabled in client config
        var config = DodgePuckConfigManager.LoadClientConfig();
        if (!config.EnableHitSounds) return;
        
        // Apply volume multiplier from config
        volume *= config.HitSoundVolume;

        // Touch serverHasMod so it isn't "assigned but never used" and also log a rare race.
        if (!IsServer && !serverHasMod)
            Debug.Log("[DodgeBallSounds] Received play before PONG (serverHasMod=false). Proceeding.");

        var type = (SoundType)typeInt;
        if (!Library.TryGetValue(type, out var list) || list == null || list.Count == 0)
        {
            // Silently skip - no need to spam logs for missing sound types
            return;
        }

        int idx = Mathf.Abs(seed) % list.Count;
        var filename = list[idx];
        //Debug.Log($"[DodgeBallSounds] PlayV2 type={type} seed={seed} -> '{filename}' ({idx}/{list.Count}) vol={volume:F2}");
        SoundRuntime.PlayClip(filename, position, volume);
    }

    internal static void Broadcast(SoundType type, Vector3 position, float volume)
    {
        if (!IsServer || NetworkManager.Singleton == null || !CanRegister) return;

        int seed = UnityEngine.Random.Range(int.MinValue, int.MaxValue);
        using (var writer = new FastBufferWriter(64, Allocator.Temp))
        {
            writer.WriteValueSafe((int)type);
            writer.WriteValueSafe(seed);
            writer.WriteValueSafe(position);
            writer.WriteValueSafe(volume);
            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(MsgPlayV2, writer);
        }

        int recipients = 0;
        try { recipients = NetworkManager.Singleton.ConnectedClientsIds.Count; } catch { }
        //Debug.Log($"[DodgeBallSounds] Broadcast type={type} seed={seed} vol={volume:F2} pos={position} to clients={recipients}");
    }

    internal static void Broadcast(string filename, Vector3 position, float volume)
    {
        if (!IsServer || NetworkManager.Singleton == null || !CanRegister) return;

        using (var writer = new FastBufferWriter(256, Allocator.Temp))
        {
            writer.WriteValueSafe(filename);
            writer.WriteValueSafe(position);
            writer.WriteValueSafe(volume);

            NetworkManager.Singleton.CustomMessagingManager.SendNamedMessageToAll(MsgPlay, writer);
        }
        int recipients = 0;
        try { recipients = NetworkManager.Singleton.ConnectedClientsIds.Count; } catch { }
        //Debug.Log($"[DodgeBallSounds] Broadcast(legacy) file='{filename}' vol={volume:F2} pos={position} to clients={recipients}");
    }

    // ====== Runtime loader/player ======
    internal static class SoundRuntime
    {
        public static void PlayClip(string filename, Vector3 position, float volume)
        {
            CoroutineHost.Start(Play(filename, position, volume));
        }

        private static IEnumerator Play(string filename, Vector3 position, float volume)
        {
            string full = FindOnSearchPaths(filename);
            if (string.IsNullOrEmpty(full) || !File.Exists(full))
            {
                Debug.LogError($"[DodgeBallSounds] Missing sound on client: {filename} (searched: {string.Join(" | ", SoundSearchPaths)})");
                yield break;
            }

            string url;
            try
            {
                url = new Uri(full).AbsoluteUri; // robust file:///
            }
            catch
            {
                url = "file:///" + full.Replace('\\', '/');
            }

            //Debug.Log($"[DodgeBallSounds] Loading audio: {url}");

            using (var www = UnityWebRequestMultimedia.GetAudioClip(url, GetAudioType(filename)))
            {
                yield return www.SendWebRequest();

                if (www.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError($"[DodgeBallSounds] Failed load {filename}: {www.error}");
                    yield break;
                }

                var clip = DownloadHandlerAudioClip.GetContent(www);
                if (!clip)
                {
                    Debug.LogError($"[DodgeBallSounds] Null clip for {filename}");
                    yield break;
                }

                AudioSource.PlayClipAtPoint(clip, position, Mathf.Clamp01(volume * SettingsManager.Instance.GlobalVolume * SettingsManager.Instance.GameVolume));
                //Debug.Log($"[DodgeBallSounds] Played {filename} @ {position} vol={volume:F2}");
            }
        }

        private static string FindOnSearchPaths(string filename)
        {
            foreach (var dir in SoundSearchPaths)
            {
                try
                {
                    var candidate = Path.Combine(dir, filename);
                    if (File.Exists(candidate)) return candidate;
                }
                catch { /* ignore */ }
            }
            if (!string.IsNullOrEmpty(SoundsPath))
            {
                var candidate = Path.Combine(SoundsPath, filename);
                if (File.Exists(candidate)) return candidate;
            }
            return string.Empty;
        }

        private static AudioType GetAudioType(string filename)
        {
            var ext = Path.GetExtension(filename).ToLowerInvariant();
            if (ext == ".wav") return AudioType.WAV;
            if (ext == ".ogg") return AudioType.OGGVORBIS;
            if (ext == ".mp3") return AudioType.MPEG;
            return AudioType.UNKNOWN;
        }
    }
}

internal class CoroutineHost : MonoBehaviour
{
    private static CoroutineHost _instance;
    public static CoroutineHost Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("DodgeBallSounds_Coroutines");
                GameObject.DontDestroyOnLoad(go);
                _instance = go.AddComponent<CoroutineHost>();
            }
            return _instance;
        }
    }
    public static Coroutine Start(IEnumerator routine) => Instance.StartCoroutine(routine);
}

public enum SoundType
{
    PuckHitBoards,
    PuckHitBoardsSlow,
    PuckHitGlass,
    PuckHitGlassSlow,
    PuckHitIce,
    PuckShot,
    PuckShotSlow,
    PuckStickHandling
}

[HarmonyPatch]
public static class DodgeBallSoundPatches
{
    private static float  stickIceContactTime = 0f;
    private static bool   stickOnIce = false;
    private static Vector3 lastStickPosition = Vector3.zero;
    private static float  totalDragDistance = 0f;
    private static float  maxStickSpeed = 0f;

    // === Tunables (tightened to avoid false slapshots on receptions) ===
    private static float  minimumDragTime          = 0.08f;   // small but non-zero
    private static float  minimumDragDistance      = 0.20f;   // require real drag
    private static float  maximumTimeBetween       = 1.20f;   // shorter window
    private static float  minimumShotForce         = 7.5f;    // slightly higher
    private static float  fastShotForceThreshold   = 11.0f;   // up from 10
    private static float  minStickSpeedForShot     = 2.8f;    // need some whip
    private static float  minGroundedBeforeShot    = 0.06f;   // must be on ice briefly

    // Pass-reception filter (heuristic)
    private static float  passReceptionSpeed       = 6.0f;    // puck speed suggesting a pass
    private static float  tinyDragTime             = 0.04f;   // "basically no drag"
    private static float  tinyDragDistance         = 0.06f;

    private static bool   debugShotDecisions       = false;

    [HarmonyPatch(typeof(StickPositioner), "OnGrounded", typeof(GameObject))]
    [HarmonyPrefix]
    public static bool StickGroundedOverride(GameObject ground, StickPositioner __instance)
    {
        try
        {
            if (__instance.IsGrounded) return true;

            if (ground && ground.layer == LayerMask.NameToLayer("Ice"))
            {
                stickIceContactTime = Time.time;
                stickOnIce = true;
                lastStickPosition = __instance.transform.position;
                totalDragDistance = 0f;
                maxStickSpeed = 0f;
                __instance.StartCoroutine(TrackStickMovement(__instance));
            }
        }
        catch (Exception ex) { Debug.LogError("[DodgeBallSounds] StickGroundedOverride: " + ex.Message); }
        return true;
    }

    private static IEnumerator TrackStickMovement(StickPositioner stick)
    {
        while (stick != null && stickOnIce && stick)
        {
            var cur = stick.transform.position;
            totalDragDistance += Vector3.Distance(cur, lastStickPosition);
            maxStickSpeed = Mathf.Max(maxStickSpeed, (cur - lastStickPosition).magnitude / Mathf.Max(Time.deltaTime, 0.0001f));
            lastStickPosition = cur;
            yield return null;
        }
        yield break;
    }

    [HarmonyPatch(typeof(StickPositioner), "OnUngrounded")]
    [HarmonyPrefix]
    public static bool StickUngroundedOverride(StickPositioner __instance)
    {
        try { if (stickOnIce) stickOnIce = false; }
        catch (Exception ex) { Debug.LogError("[DodgeBallSounds] StickUngroundedOverride: " + ex.Message); }
        return true;
    }

    private static bool IsStickObject(GameObject go, string layerName)
    {
        if (go == null || !go) return false;
        if (layerName == "Stick") return true;
        //if (go.CompareTag("Stick")) return true;
        var n = go.name ?? "";
        return n.IndexOf("stick", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // Reflection-based Rigidbody speed (avoids PhysicsModule ref and obsolete warnings)
    private static bool? _rbHasLinearVelocity;
    private static float GetRigidbodySpeed(UnityEngine.Component rbComp)
    {
        try
        {
            if (!rbComp) return 0f;
            var rbType = rbComp.GetType();

            if (_rbHasLinearVelocity == null)
                _rbHasLinearVelocity = rbType.GetProperty("linearVelocity") != null;

            if (_rbHasLinearVelocity == true)
            {
                var prop = rbType.GetProperty("linearVelocity");
                if (prop != null)
                {
                    var vel = (Vector3)prop.GetValue(rbComp, null);
                    return vel.magnitude;
                }
            }
            else
            {
                var prop = rbType.GetProperty("velocity");
                if (prop != null)
                {
                    var vel = (Vector3)prop.GetValue(rbComp, null);
                    return vel.magnitude;
                }
            }
        }
        catch { /* ignore */ }
        return 0f;
    }

    [HarmonyPatch(typeof(Puck), "OnDeferredCollision", typeof(GameObject), typeof(float))]
    [HarmonyPrefix]
    public static bool PuckCollisionOverride(GameObject gameObject, float force, Puck __instance)
    {
        try
        {
            if (!gameObject) return true;

            string layer = LayerMask.LayerToName(gameObject.layer);
            var pos = __instance.transform.position;

            if (IsStickObject(gameObject, layer))
            {
                // Current puck speed (for pass heuristic), via reflection (no PhysicsModule dependency)
                float puckSpeed = 0f;
                try
                {
                    var rb = __instance.GetComponent("Rigidbody"); // Component or null
                    if (rb != null) puckSpeed = GetRigidbodySpeed((UnityEngine.Component)rb);
                }
                catch { /* ignore */ }

                float sinceIce = (stickIceContactTime > 0f) ? (Time.time - stickIceContactTime) : float.MaxValue;
                float dragTime = stickOnIce && stickIceContactTime > 0f ? (Time.time - stickIceContactTime) : 0f;

                bool groundedBeforeOK = stickOnIce && sinceIce >= minGroundedBeforeShot;
                bool timeOK   = sinceIce <= maximumTimeBetween;
                bool forceOK  = force >= minimumShotForce;
                bool timeDrag = dragTime >= minimumDragTime;
                bool distOK   = totalDragDistance >= minimumDragDistance;
                bool speedOK  = maxStickSpeed >= minStickSpeedForShot;

                // If it looks like a clean pass reception (fast incoming puck, almost no drag), never treat as slapshot
                bool looksLikePassReception =
                    (dragTime < tinyDragTime) &&
                    (totalDragDistance < tinyDragDistance) &&
                    (puckSpeed >= passReceptionSpeed);

                bool slapshot = groundedBeforeOK && timeOK && forceOK && distOK && (timeDrag || speedOK) && !looksLikePassReception;

                if (debugShotDecisions)
                {
                    Debug.Log($"[DodgeBallSounds] pass?={looksLikePassReception} " +
                              $"puckSpd={puckSpeed:F2} force={force:F2} sinceIce={sinceIce:F2}s " +
                              $"dragTime={dragTime:F2}s dragDist={totalDragDistance:F2} maxStickSpd={maxStickSpeed:F2} -> shot={slapshot}");
                }

                if (slapshot)
                {
                    var cat = (force >= fastShotForceThreshold) ? SoundType.PuckShot : SoundType.PuckShotSlow;
                    DodgeBallSounds.Broadcast(cat, pos, Volume(force, 30f, 0.3f));
                    ResetStick();
                    return false;
                }
                else
                {
                    DodgeBallSounds.Broadcast(SoundType.PuckStickHandling, pos, Volume(force, 20f, 0.2f));
                    return false;
                }
            }

            if (layer == "Ice")
            {
                if (force < 2f) return true;
                DodgeBallSounds.Broadcast(SoundType.PuckHitIce, pos, Volume(force, 25f, 0.10f));
                return false;
            }

            if (layer == "Boards")
            {
                if (force < 0.5f) return false;

                float puckY = pos.y;
                bool isGlass = puckY > 2.0f;

                if (isGlass)
                {
                    var category = (force < 8f) ? SoundType.PuckHitGlassSlow : SoundType.PuckHitGlass;
                    DodgeBallSounds.Broadcast(category, pos, Volume(force, 14f, 0.10f));
                }
                else
                {
                    var category = (force < 10f) ? SoundType.PuckHitBoardsSlow : SoundType.PuckHitBoards;
                    DodgeBallSounds.Broadcast(category, pos, Volume(force, 19f, 0.15f));
                }
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("[DodgeBallSounds] PuckCollisionOverride: " + ex);
            return true;
        }
    }

    private static void ResetStick()
    {
        stickOnIce = false;
        totalDragDistance = 0f;
        maxStickSpeed = 0f;
        // stickIceContactTime left as-is; next OnGrounded will refresh it.
    }

    private static float Volume(float force, float scale, float min) =>
        Mathf.Max(min, Mathf.Clamp01(force / scale));
}
