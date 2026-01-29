using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using UnityEngine;
using HarmonyLib;
using System.Reflection;

/// <summary>
/// DodgePuck Mod - Transforms Puck into a dodgeball game
/// Features:
/// - Players fall when hit by pucks
/// - Players revive one at a time when pucks enter the goal
/// - Center line boundary restriction
/// - Warmup pucks spawn instead of single puck
/// - Team elimination win condition
/// - Adjusted spawn positions for dodgeball gameplay
/// </summary>
public enum FallReason
{
    None,              // Not fallen
    PuckHit,           // Hit by puck - requires goal to revive
    CenterOffside,     // Crossed center line - requires goal to revive + push back
    DefensiveOffside,  // Went too far back - requires goal to revive (no pushback)
    Natural            // Natural fall (tackle, slip, etc) - can stand up normally
}

public class DodgePuckMod : MonoBehaviour, IPuckMod
{
    // Mod state tracking
    public bool isEnabled = false;
    private bool eventsSubscribed = false;
    private static DodgePuckMod instance;
    private Harmony harmony;
    private GameObject helperObject;
    private DodgePuckHelper helper;
    private GameObject settingsUIObject;
    private DodgePuckSettingsUI settingsUI;
    private GameObject ballsModObject;
    private Balls ballsComponent;
    private GameObject iceSkinManagerObject;
    private IceSkinManager iceSkinManagerComponent;
    private static Dictionary<ulong, FallReason> fallenPlayers = new Dictionary<ulong, FallReason>();
    private static Dictionary<PlayerTeam, Queue<ulong>> revivaQueue = new Dictionary<PlayerTeam, Queue<ulong>>();
    private Dictionary<ulong, float> lastOffsideTime = new Dictionary<ulong, float>();
    private const float OFFSIDE_COOLDOWN = 2f;
    
    // Static accessor for Harmony patches
    public static DodgePuckMod Instance => instance;
    
    // Static HashSet for suppressing standup - accessible from static Harmony patches (must be public)
    public static readonly HashSet<ulong> SuppressedStandUp = new HashSet<ulong>();
    
    // Static cooldown for kill feed messages to prevent spam
    public static readonly Dictionary<ulong, float> lastKillFeedTime = new Dictionary<ulong, float>();
    public const float KILL_FEED_COOLDOWN = 1f; // 1 second cooldown between kill feed messages for same player
    
    // Track who last shot each puck (for kill attribution)
    public static readonly Dictionary<int, ulong> puckLastShooter = new Dictionary<int, ulong>(); // puck instanceID -> shooter clientID
    public static readonly Dictionary<int, float> puckShooterTimestamp = new Dictionary<int, float>(); // puck instanceID -> Time.time when shooter was set
    public const float SHOOTER_LOCK_TIME = 0.5f; // Shooter can't be changed within 0.5s of being set (prevents deflection misattribution)
    
    // Flag to prevent double-counting when period ends immediately after elimination
    private static bool justAwardedPoint = false;
    // Guard to prevent multiple points within the same period from any source
    private static bool pointAwardedThisPeriod = false;
    
    // Configuration
    private const float SPAWN_POSITION_OFFSET = 11.5f; // How far back to move spawns
    private const float GOALIE_SPAWN_OFFSET = 10f; // Move goalies out of bounds so they can't be played
    public static float DEFENSIVE_OFFSIDE_OFFSET = 4.25f; // Secondary offside line behind LD/RD - MAKE THIS PUBLIC STATIC so Harmony patch can read it
    private const float CENTER_LINE_Z = 0f; // Center line position
    private const float PUCK_KNOCKDOWN_SPEED_THRESHOLD = 0f; // Min puck speed to knock down player
    
    // Cached references
    private Dictionary<PlayerPosition, Vector3> originalPositions = new Dictionary<PlayerPosition, Vector3>();
    private bool positionsAdjusted = false;
    
    public bool OnEnable()
    {
        try
        {
            Debug.Log("[DodgePuckMod] === Starting OnEnable ===");
            
            instance = this;
            Debug.Log("[DodgePuckMod] Set instance");
            
            // Create helper GameObject that can run coroutines
            try
            {
                helperObject = new GameObject("DodgePuckHelper");
                Debug.Log("[DodgePuckMod] Created GameObject");
                
                UnityEngine.Object.DontDestroyOnLoad(helperObject);
                Debug.Log("[DodgePuckMod] Called DontDestroyOnLoad");
                
                helper = helperObject.AddComponent<DodgePuckHelper>();
                Debug.Log("[DodgePuckMod] Added DodgePuckHelper component");
                
                helper.Initialize(this);
                Debug.Log("[DodgePuckMod] Initialized helper");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckMod] Error creating helper: {ex.Message}\n{ex.StackTrace}");
                // Continue anyway, we can work without the helper for now
            }
            
            // Create settings UI
            try
            {
                Debug.Log("[DodgePuckMod] Creating settings UI");
                settingsUIObject = new GameObject("DodgePuckSettingsUI");
                UnityEngine.Object.DontDestroyOnLoad(settingsUIObject);
                settingsUI = settingsUIObject.AddComponent<DodgePuckSettingsUI>();
                Debug.Log("[DodgePuckMod] Settings UI created");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckMod] Error creating settings UI: {ex.Message}\n{ex.StackTrace}");
            }
            
            // Apply Harmony patches
            try
            {
                Debug.Log("[DodgePuckMod] Creating Harmony instance");
                harmony = new Harmony("com.dodgepuck.mod");
                
                Debug.Log("[DodgePuckMod] Patching all methods");
                harmony.PatchAll();
                
                // Log all applied patches
                var patchedMethods = harmony.GetPatchedMethods();
                Debug.Log($"[DodgePuckMod] Applied Harmony patches. Total patched methods: {patchedMethods.Count()}");
                foreach (var method in patchedMethods)
                {
                    Debug.Log($"[DodgePuckMod] Patched: {method.DeclaringType?.Name}.{method.Name}");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckMod] Error applying Harmony patches: {ex.Message}\n{ex.StackTrace}");
                // Continue anyway
            }
            
            // Enable Balls mod component
            try
            {
                Debug.Log("[DodgePuckMod] Enabling Balls mod component");
                ballsModObject = new GameObject("BallsMod");
                UnityEngine.Object.DontDestroyOnLoad(ballsModObject);
                ballsComponent = ballsModObject.AddComponent<Balls>();
                ballsComponent.Enable();
                Debug.Log("[DodgePuckMod] Balls mod component enabled");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckMod] Error enabling Balls mod: {ex.Message}\n{ex.StackTrace}");
            }
            
            // Enable Ice Skin Manager
            try
            {
                Debug.Log("[DodgePuckMod] Enabling Ice Skin Manager");
                iceSkinManagerObject = new GameObject("IceSkinManager");
                UnityEngine.Object.DontDestroyOnLoad(iceSkinManagerObject);
                iceSkinManagerComponent = iceSkinManagerObject.AddComponent<IceSkinManager>();
                iceSkinManagerComponent.Enable();
                Debug.Log("[DodgePuckMod] Ice Skin Manager enabled");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckMod] Error enabling Ice Skin Manager: {ex.Message}\n{ex.StackTrace}");
            }
            
            // Initialize revival queues
            try
            {
                Debug.Log("[DodgePuckMod] Initializing revival queues");
                revivaQueue[PlayerTeam.Blue] = new Queue<ulong>();
                revivaQueue[PlayerTeam.Red] = new Queue<ulong>();
                Debug.Log("[DodgePuckMod] Revival queues initialized");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckMod] Error initializing queues: {ex.Message}\n{ex.StackTrace}");
            }
            
            // Subscribe to game events - this might fail if EventManager isn't ready yet
            // We'll try again later if needed
            try
            {
                Debug.Log("[DodgePuckMod] Attempting to subscribe to events");
                SubscribeToEvents();
                eventsSubscribed = true;
                Debug.Log("[DodgePuckMod] Events subscribed successfully");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DodgePuckMod] Could not subscribe to events yet (EventManager may not be ready): {ex.Message}");
                Debug.LogWarning("[DodgePuckMod] Will retry event subscription when game starts");
                eventsSubscribed = false;
            }
            
            isEnabled = true;
            Debug.Log("[DodgePuckMod] === DodgePuck mod enabled successfully ===");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] FATAL ERROR enabling mod: {ex.Message}\n{ex.StackTrace}");
            
            // Even if we fail, return true to let the mod load
            isEnabled = true;
            return true;
        }
    }

    public bool OnDisable()
    {
        try
        {
            Debug.Log("[DodgePuckMod] Disabling DodgePuck mod");
            
            // Disable and destroy Balls mod
            if (ballsComponent != null)
            {
                ballsComponent.Disable();
                ballsComponent = null;
            }
            if (ballsModObject != null)
            {
                UnityEngine.Object.Destroy(ballsModObject);
                ballsModObject = null;
            }
            
            // Disable and destroy Ice Skin Manager
            if (iceSkinManagerComponent != null)
            {
                iceSkinManagerComponent.Disable();
                iceSkinManagerComponent = null;
            }
            if (iceSkinManagerObject != null)
            {
                UnityEngine.Object.Destroy(iceSkinManagerObject);
                iceSkinManagerObject = null;
            }
            
            // Destroy helper GameObject
            if (helperObject != null)
            {
                UnityEngine.Object.Destroy(helperObject);
                helperObject = null;
                helper = null;
            }
            
            // Destroy settings UI
            if (settingsUIObject != null)
            {
                UnityEngine.Object.Destroy(settingsUIObject);
                settingsUIObject = null;
                settingsUI = null;
            }
            
            // Unpatch Harmony
            if (harmony != null)
            {
                harmony.UnpatchSelf();
                Debug.Log("[DodgePuckMod] Removed Harmony patches");
            }
            
            // Unsubscribe from events
            UnsubscribeFromEvents();
            
            // Clear state
            fallenPlayers.Clear();
            revivaQueue[PlayerTeam.Blue].Clear();
            revivaQueue[PlayerTeam.Red].Clear();
            
            // Reset position adjustment flag
            positionsAdjusted = false;
            originalPositions.Clear();
            
            isEnabled = false;
            Debug.Log("[DodgePuckMod] DodgePuck mod disabled successfully");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error disabling mod: {ex.Message}\n{ex.StackTrace}");
            return false;
        }
    }
    
    private void SubscribeToEvents()
    {
        try
        {
            var eventManager = MonoBehaviourSingleton<EventManager>.Instance;
            if (eventManager == null)
            {
                Debug.LogWarning("[DodgePuckMod] EventManager instance not found - may not be initialized yet");
                throw new Exception("EventManager not ready");
            }
            
            // Listen for puck collisions with players
            eventManager.AddEventListener("Event_OnPuckSpawned", new Action<Dictionary<string, object>>(OnPuckSpawned));
            
            // Listen for goal events - intercept BEFORE game processes them
            eventManager.AddEventListener("Event_Server_OnPuckEnterTeamGoal", new Action<Dictionary<string, object>>(OnPuckEnterTeamGoal));
            
            // Listen for game phase changes
            eventManager.AddEventListener("Event_OnGamePhaseChanged", new Action<Dictionary<string, object>>(OnGamePhaseChanged));
            
            // Listen for player spawns
            eventManager.AddEventListener("Event_OnPlayerBodySpawned", new Action<Dictionary<string, object>>(OnPlayerBodySpawned));
            
            // Intercept player collisions for puck hits
            eventManager.AddEventListener("Event_OnPlayerBodySpawned", new Action<Dictionary<string, object>>(OnPlayerBodySpawnedForCollision));
            
            // Listen for player disconnects to clean up revival queue
            eventManager.AddEventListener("Event_OnClientDisconnected", new Action<Dictionary<string, object>>(OnPlayerDisconnected));
            
            Debug.Log("[DodgePuckMod] Subscribed to game events");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[DodgePuckMod] Could not subscribe to events: {ex.Message}");
            throw; // Re-throw so caller knows subscription failed
        }
    }
    
    private void UnsubscribeFromEvents()
    {
        try
        {
            var eventManager = MonoBehaviourSingleton<EventManager>.Instance;
            if (eventManager == null) return;
            
            eventManager.RemoveEventListener("Event_OnPuckSpawned", new Action<Dictionary<string, object>>(OnPuckSpawned));
            eventManager.RemoveEventListener("Event_OnGamePhaseChanged", new Action<Dictionary<string, object>>(OnGamePhaseChanged));
            eventManager.RemoveEventListener("Event_Server_OnPuckEnterTeamGoal", new Action<Dictionary<string, object>>(OnPuckEnterTeamGoal));
            eventManager.RemoveEventListener("Event_OnPlayerBodySpawned", new Action<Dictionary<string, object>>(OnPlayerBodySpawned));
            eventManager.RemoveEventListener("Event_OnClientDisconnected", new Action<Dictionary<string, object>>(OnPlayerDisconnected));
            
            Debug.Log("[DodgePuckMod] Unsubscribed from game events");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error unsubscribing from events: {ex.Message}");
        }
    }
    
    private void OnPuckSpawned(Dictionary<string, object> message)
    {
        try
        {
            Debug.Log($"[DodgePuckMod] OnPuckSpawned called - isEnabled={isEnabled}, helper={(helper != null ? "exists" : "null")}");
            
            if (!isEnabled || helper == null) return;
            
            Puck puck = message["puck"] as Puck;
            if (puck == null)
            {
                Debug.LogWarning("[DodgePuckMod] OnPuckSpawned: puck is null!");
                return;
            }
            
            Debug.Log($"[DodgePuckMod] Passing puck to helper for monitoring");
            // Let helper monitor puck collisions
            helper.MonitorPuck(puck);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnPuckSpawned: {ex.Message}\n{ex.StackTrace}");
        }
    }
    // Track recent hits across calls
    private HashSet<ulong> recentHits = new HashSet<ulong>();
    private Dictionary<ulong, float> hitTimers = new Dictionary<ulong, float>();
    private const float HIT_COOLDOWN = 1f;
    
    public void CheckCollisionsAndBoundaries(Puck puck)
    {
        if (puck == null || !NetworkManager.Singleton.IsServer) return;
        
        try
        {
            // Update hit cooldown timers
            List<ulong> expiredHits = new List<ulong>();
            foreach (var kvp in hitTimers)
            {
                if (Time.time - kvp.Value > HIT_COOLDOWN)
                {
                    expiredHits.Add(kvp.Key);
                }
            }
            foreach (var clientId in expiredHits)
            {
                hitTimers.Remove(clientId);
                recentHits.Remove(clientId);
            }
            
            // Check for collision with players via NetworkObjectCollisionBuffer
            var collisions = puck.NetworkObjectCollisionBuffer?.Buffer;
            if (collisions != null && collisions.Count > 0)
            {
                var lastCollision = collisions.LastOrDefault();
                NetworkObject networkObject;
                
                if (lastCollision.NetworkObjectReference.TryGet(out networkObject, null))
                {
                    PlayerBodyV2 playerBody = networkObject.GetComponent<PlayerBodyV2>();
                    
                    if (playerBody != null && playerBody.Player != null)
                    {
                        ulong clientId = playerBody.Player.OwnerClientId;
                        
                        // Check if puck is fast enough and player hasn't been hit recently
                        if (puck.PredictedSpeed >= PUCK_KNOCKDOWN_SPEED_THRESHOLD && !recentHits.Contains(clientId))
                        {
                            // Player hit by puck - knock them down
                            Server_KnockdownPlayer(playerBody);
                            recentHits.Add(clientId);
                            hitTimers[clientId] = Time.time;
                            Debug.Log($"[DodgePuckMod] Player hit by puck at {puck.PredictedSpeed:F1} m/s - knocked down!");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error checking puck collision: {ex.Message}");
        }
        
        // ENFORCE BOUNDARY FOR ALL PLAYERS
        try
        {
            var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
            var playerManager = NetworkBehaviourSingleton<PlayerManager>.Instance;
            
            if (gameManager != null && gameManager.Phase == GamePhase.Playing && playerManager != null)
            {
                var players = playerManager.GetSpawnedPlayers(false);
                foreach (var player in players)
                {
                    if (player == null || player.PlayerBody == null) continue;
                    
                    PlayerBodyV2 playerBody = player.PlayerBody;
                    PlayerTeam team = player.Team.Value;
                    Vector3 position = playerBody.transform.position;
                    ulong clientId = player.OwnerClientId;
                    
                    // Skip if already fallen by puck/offside
                    if (fallenPlayers.ContainsKey(clientId) && fallenPlayers[clientId] != FallReason.None) continue;
                    
                    // Blue team (negative Z): can't cross to positive Z
                    // Red team (positive Z): can't cross to negative Z
                    bool crossedLine = false;
                    
                    if (team == PlayerTeam.Blue && position.z > CENTER_LINE_Z)
                    {
                        crossedLine = true;
                    }
                    else if (team == PlayerTeam.Red && position.z < CENTER_LINE_Z)
                    {
                        crossedLine = true;
                    }
                    
                    if (crossedLine)
                    {
                        // Knock them down for crossing the line!
                        Server_KnockdownPlayer(playerBody);
                        Debug.Log($"[DodgePuckMod] *** OFFSIDES: {team} player {player.Username.Value} crossed center line at Z={position.z:F2} - KNOCKED DOWN ***");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error checking boundaries: {ex.Message}");
        }
    }
    
    private System.Collections.IEnumerator MonitorPuckCollisions(Puck puck)
    {
        // This is now obsolete - helper handles it
        yield break;
    }
    
    private System.Collections.IEnumerator MonitorPlayerPuckCollision(PlayerBodyV2 playerBody)
    {
        if (playerBody == null) yield break;
        
        Debug.Log($"[DodgePuckMod] Collision monitor coroutine STARTED for {playerBody.Player?.Username.Value}");
        
        while (playerBody != null && playerBody.gameObject != null && playerBody.Player != null)
        {
            if (!NetworkManager.Singleton.IsServer) yield break;
            
            ulong clientId = playerBody.Player.OwnerClientId;
            
            // ENFORCE CENTER LINE BOUNDARY - Check every frame
            try
            {
                var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
                if (gameManager != null && gameManager.Phase == GamePhase.Playing)
                {
                    PlayerTeam team = playerBody.Player.Team.Value;
                    Vector3 position = playerBody.transform.position;
                    
                    // Blue team (negative Z): can't cross to positive Z
                    // Red team (positive Z): can't cross to negative Z
                    bool crossedLine = false;
                    float pushDirection = 0f;
                    
                    if (team == PlayerTeam.Blue && position.z > CENTER_LINE_Z)
                    {
                        crossedLine = true;
                        pushDirection = -1f; // Push back to negative Z
                    }
                    else if (team == PlayerTeam.Red && position.z < CENTER_LINE_Z)
                    {
                        crossedLine = true;
                        pushDirection = 1f; // Push back to positive Z
                    }
                    
                    if (crossedLine)
                    {
                        // Calculate how far they've crossed
                        float distanceOverLine = Mathf.Abs(position.z - CENTER_LINE_Z);
                        
                        // Apply strong physics force to push them back (like FaceOffMod)
                        float pushForce = 500f + (distanceOverLine * 200f); // Increase force the further they cross
                        Vector3 pushVector = new Vector3(0, 0, pushDirection) * pushForce;
                        playerBody.Rigidbody.AddForce(pushVector, ForceMode.Force);
                        
                        // Dampen velocity crossing the line
                        Vector3 velocity = playerBody.Rigidbody.linearVelocity;
                        if ((pushDirection < 0 && velocity.z > 0) || (pushDirection > 0 && velocity.z < 0))
                        {
                            velocity.z *= 0.3f; // Heavily dampen crossing velocity
                            playerBody.Rigidbody.linearVelocity = velocity;
                        }
                        
                        // If they're too far over, teleport them back as well
                        if (distanceOverLine > 2f)
                        {
                            float correctedZ = (team == PlayerTeam.Blue) ? CENTER_LINE_Z - 0.5f : CENTER_LINE_Z + 0.5f;
                            Vector3 correctedPosition = new Vector3(position.x, position.y, correctedZ);
                            playerBody.transform.position = correctedPosition;
                            playerBody.Rigidbody.position = correctedPosition;
                            Debug.Log($"[DodgePuckMod] *** TELEPORTED: {team} player was {distanceOverLine:F2}m over line ***");
                        }
                        else
                        {
                            Debug.Log($"[DodgePuckMod] *** PUSHING BACK: {team} player at Z={position.z:F2}, force={pushForce:F0} ***");
                        }
                    }
                }
            }
            catch (Exception boundaryEx)
            {
                Debug.LogError($"[DodgePuckMod] Error enforcing boundary: {boundaryEx.Message}");
            }
            
            // Skip puck collision check if already fallen by puck/offside
            if (fallenPlayers.ContainsKey(clientId) && fallenPlayers[clientId] != FallReason.None)
            {
                yield return new WaitForFixedUpdate();
                continue;
            }
            
            try
            {
                // Check for any puck collisions
                var pucks = NetworkBehaviourSingleton<PuckManager>.Instance?.GetPucks(false);
                if (pucks != null)
                {
                    foreach (var puck in pucks)
                    {
                        if (puck == null) continue;
                        
                        // Check distance to player
                        float distance = Vector3.Distance(puck.transform.position, playerBody.transform.position);
                        
                        if (distance < 1f && puck.PredictedSpeed >= PUCK_KNOCKDOWN_SPEED_THRESHOLD)
                        {
                            // Check if puck is moving toward player
                            Vector3 toPlayer = (playerBody.transform.position - puck.transform.position).normalized;
                            float dot = Vector3.Dot(puck.Rigidbody.linearVelocity.normalized, toPlayer);
                            
                            if (dot > 0.5f) // Puck moving toward player
                            {
                                Server_KnockdownPlayer(playerBody);
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckMod] Error in MonitorPlayerPuckCollision: {ex.Message}");
            }
            
            yield return new WaitForFixedUpdate();
        }
    }
    
    /// <summary>
    /// Static method to add a player to the revival queue - accessible from Harmony patches
    /// </summary>
    public static void AddToRevivalQueue(ulong clientId, PlayerTeam team, FallReason reason)
    {
        try
        {
            if (!NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) return;
            
            // Ensure queues are initialized
            if (!revivaQueue.ContainsKey(PlayerTeam.Blue))
                revivaQueue[PlayerTeam.Blue] = new Queue<ulong>();
            if (!revivaQueue.ContainsKey(PlayerTeam.Red))
                revivaQueue[PlayerTeam.Red] = new Queue<ulong>();
            
            // Add to fallen players
            fallenPlayers[clientId] = reason;
            
            // Add to revival queue
            if (!revivaQueue[team].Contains(clientId))
            {
                revivaQueue[team].Enqueue(clientId);
                Debug.Log($"[DodgePuckMod] Added {clientId} to {team} revival queue (reason: {reason})");
            }
            
            // Check win condition after adding player to queue
            Debug.Log($"[DodgePuckMod] Calling CheckWinCondition after adding player {clientId}");
            CheckWinCondition();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in AddToRevivalQueue: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Register a player as knocked down by a puck
    /// Called from the Harmony patch when puck collision is detected
    /// </summary>
    public void RegisterPuckKnockdown(PlayerBodyV2 playerBody)
    {
        try
        {
            Debug.Log($"[DodgePuckMod] RegisterPuckKnockdown called, IsServer={NetworkManager.Singleton?.IsServer}");
            
            if (!NetworkManager.Singleton.IsServer) return;
            if (playerBody == null || playerBody.Player == null) return;
            
            ulong clientId = playerBody.Player.OwnerClientId;
            
            Debug.Log($"[DodgePuckMod] RegisterPuckKnockdown: clientId={clientId}, already fallen={fallenPlayers.ContainsKey(clientId)}");
            
            // Check if already fallen by puck/offside
            if (fallenPlayers.ContainsKey(clientId) && fallenPlayers[clientId] != FallReason.None) return;
            
            // Mark as fallen by PUCK HIT - THIS PREVENTS THEM FROM STANDING UP UNTIL GOAL
            fallenPlayers[clientId] = FallReason.PuckHit;
            
            // Add to static suppression set for Harmony patches
            SuppressedStandUp.Add(clientId);
            
            // Add to revival queue for their team
            PlayerTeam team = playerBody.Player.Team.Value;
            if (!revivaQueue[team].Contains(clientId))
            {
                revivaQueue[team].Enqueue(clientId);
            }
            
            Debug.Log($"[DodgePuckMod] Registered PUCK HIT knockdown for {playerBody.Player.Username.Value} - added to {team} revival queue (position {revivaQueue[team].Count})");

            // Do NOT freeze immediately here; allow the player's fall animation/physics to play out.
            // The player will be prevented from standing up by the fallenPlayers flag until revived.

            // Check win condition
            CheckWinCondition();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error registering puck knockdown: {ex.Message}");
        }
    }
    
    public void Server_KnockdownPlayer(PlayerBodyV2 playerBody, FallReason reason = FallReason.CenterOffside)
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            if (playerBody == null || playerBody.Player == null) return;
            
            ulong clientId = playerBody.Player.OwnerClientId;
            
            // Check if already fallen by puck/offside
            if (fallenPlayers.ContainsKey(clientId) && fallenPlayers[clientId] != FallReason.None) return;
            
            // Mark as fallen with the specific reason
            fallenPlayers[clientId] = reason;
            
            // Add to static suppression set for Harmony patches
            SuppressedStandUp.Add(clientId);
            
            // Add to revival queue for puck/offside knockdowns
            if (reason == FallReason.PuckHit || reason == FallReason.CenterOffside || reason == FallReason.DefensiveOffside)
            {
                PlayerTeam team = playerBody.Player.Team.Value;
                if (!revivaQueue[team].Contains(clientId))
                {
                    revivaQueue[team].Enqueue(clientId);
                    Debug.Log($"[DodgePuckMod] Added player {clientId} to {team} revival queue (position {revivaQueue[team].Count})");
                }
                else
                {
                    Debug.LogWarning($"[DodgePuckMod] Player {clientId} already in {team} revival queue");
                }
            }
            
            // Force player to slip and fall
            playerBody.OnSlip();
            
            // NO FREEZE - players just stay down until revived by goal
            
            Debug.Log($"[DodgePuckMod] Player {playerBody.Player.Username.Value} knocked down - Reason: {reason}");
            
            // Check win condition
            CheckWinCondition();
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error knocking down player: {ex.Message}");
        }
    }
    
    public bool IsPlayerFallen(ulong clientId)
    {
        // Only return true if player is fallen AND it was from puck/offside (requires goal revival)
        return fallenPlayers.ContainsKey(clientId) && 
               (fallenPlayers[clientId] == FallReason.PuckHit || 
                fallenPlayers[clientId] == FallReason.CenterOffside || 
                fallenPlayers[clientId] == FallReason.DefensiveOffside);
    }

    private System.Collections.IEnumerator DelayedFreeze(PlayerBodyV2 playerBody, float delay)
    {
        yield return new WaitForSeconds(delay);
        try
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && playerBody != null && playerBody.Player != null)
            {
                playerBody.Server_Freeze();
            }
        }
        catch { }
    }

    /// <summary>
    /// Centralized offside handling with debounce and logging. Returns true if an offside was handled (knockdown triggered).
    /// </summary>
    public bool TryHandleOffside(PlayerBodyV2 playerBody, float centerZ, float avgBlue, float avgRed, bool blueIsNegativeSide, float margin)
    {
        try
        {
            if (playerBody == null || playerBody.Player == null) return false;
            ulong clientId = playerBody.Player.OwnerClientId;

            // Skip if already fallen by puck/offside
            if (fallenPlayers.ContainsKey(clientId) && fallenPlayers[clientId] != FallReason.None) return false;

            // Determine crossing relative to centerZ
            Vector3 position = playerBody.transform.position;
            bool crossed = false;
            if (blueIsNegativeSide)
            {
                if (playerBody.Player.Team.Value == PlayerTeam.Blue && position.z > centerZ + margin) crossed = true;
                if (playerBody.Player.Team.Value == PlayerTeam.Red && position.z < centerZ - margin) crossed = true;
            }
            else
            {
                if (playerBody.Player.Team.Value == PlayerTeam.Blue && position.z < centerZ - margin) crossed = true;
                if (playerBody.Player.Team.Value == PlayerTeam.Red && position.z > centerZ + margin) crossed = true;
            }

            if (!crossed) return false;

            float now = Time.time;
            if (lastOffsideTime.ContainsKey(clientId) && now - lastOffsideTime[clientId] < OFFSIDE_COOLDOWN)
            {
                // Recently handled, ignore to avoid spam
                return false;
            }

            lastOffsideTime[clientId] = now;

            Debug.Log($"[DodgePuckMod] OFFSIDE detected: team={playerBody.Player.Team.Value}, player={playerBody.Player.Username.Value}, posZ={position.z:F2}, centerZ={centerZ:F2}");

            // Trigger knockdown using existing server method
            Server_KnockdownPlayer(playerBody);
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in TryHandleOffside: {ex.Message}");
            return false;
        }
    }
    
    private void OnGamePhaseChanged(Dictionary<string, object> message)
    {
        try
        {
            if (!isEnabled) return;
            
            // Retry event subscription if it failed during OnEnable
            if (!eventsSubscribed)
            {
                try
                {
                    SubscribeToEvents();
                    eventsSubscribed = true;
                    Debug.Log("[DodgePuckMod] Successfully subscribed to events on retry");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[DodgePuckMod] Event subscription retry failed: {ex.Message}");
                }
            }
            
            GamePhase newPhase = (GamePhase)message["newGamePhase"];
            
            // Check for end of period - award point to team with more players standing
            if (newPhase == GamePhase.PeriodOver && NetworkManager.Singleton.IsServer)
            {
                CheckEndOfPeriodWinner();
            }
            
            // Adjust spawn positions when game starts
            if (newPhase == GamePhase.Warmup || newPhase == GamePhase.FaceOff)
            {
                AdjustSpawnPositions();
            }
            
            // Spawn pucks when game starts playing
            if (newPhase == GamePhase.Playing)
            {
                SpawnDodgeballPucks();
            }
            
            // Reset fallen players at start of each phase
            if (newPhase == GamePhase.FaceOff)
            {
                ResetFallenPlayers();
                // Reset per-period award guard
                pointAwardedThisPeriod = false;
                justAwardedPoint = false;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnGamePhaseChanged: {ex.Message}");
        }
    }
    
    private void OnPuckEnterTeamGoal(Dictionary<string, object> message)
    {
        try
        {
            if (!isEnabled || !NetworkManager.Singleton.IsServer) return;
            
            Puck puck = message["puck"] as Puck;
            PlayerTeam team = (PlayerTeam)message["team"];
            
            if (puck == null) return;
            
            // SUPPRESS BASE GAME GOAL SCORING
            // In dodgeball mode, goals only revive players, they don't score points
            // Points are only awarded when a team is eliminated
            
            // Determine which team scored (opposite of goal's team)
            // If puck enters Red team's goal, Blue team scored
            PlayerTeam scoringTeam = (team == PlayerTeam.Blue) ? PlayerTeam.Red : PlayerTeam.Blue;
            
            Debug.Log($"[DodgePuckMod] Goal scored! {scoringTeam} scored on {team}'s goal");
            Debug.Log($"[DodgePuckMod] Revival queue status - Blue: {revivaQueue[PlayerTeam.Blue].Count}, Red: {revivaQueue[PlayerTeam.Red].Count}");
            Debug.Log($"[DodgePuckMod] Fallen players: {fallenPlayers.Count}, Suppressed standup: {SuppressedStandUp.Count}");
            
            // Get team colors
            string scoringTeamColor = scoringTeam == PlayerTeam.Blue ? "#0066CCFF" : "#FF0000FF";
            string scoringTeamName = $"<color={scoringTeamColor}><b>{scoringTeam.ToString().ToUpper()}</b></color>";
            
            // Revive one player from the scoring team
            if (revivaQueue[scoringTeam].Count > 0)
            {
                ulong clientId = revivaQueue[scoringTeam].Dequeue();
                
                // Get player info for the message
                var playerManager = NetworkBehaviourSingleton<PlayerManager>.Instance;
                Player player = playerManager?.GetPlayerByClientId(clientId);
                string playerName = player != null ? player.Username.Value.ToString() : "Unknown";
                
                // Apply team color to player name
                string coloredPlayerName = $"<color={scoringTeamColor}><b>{playerName}</b></color>";
                
                RevivePlayer(clientId);
                
                // Broadcast revival message with team colors
                string broadcastMessage = $"<b>{scoringTeamName} scored! {coloredPlayerName} has been revived!</b>";
                BroadcastMessage(broadcastMessage);
                
                Debug.Log($"[DodgePuckMod] {scoringTeam} team scored goal - revived {playerName}");
            }
            else
            {
                // No one to revive
                string broadcastMessage = $"<b>{scoringTeamName} scored! No players revived.</b>";
                BroadcastMessage(broadcastMessage);
                
                Debug.Log($"[DodgePuckMod] {scoringTeam} team scored goal but no players to revive");
            }
            
            // Despawn the puck that entered the goal and respawn it at center
            RespawnPuckAtCenter(puck);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnPuckEnterTeamGoal: {ex.Message}");
        }
    }
    
    private void OnPlayerBodySpawned(Dictionary<string, object> message)
    {
        try
        {
            if (!isEnabled) return;
            
            PlayerBodyV2 playerBody = message["playerBody"] as PlayerBodyV2;
            if (playerBody == null || playerBody.Player == null) return;
            
            // Check if this is a goalie and start monitoring them
            if (playerBody.Player.PlayerPosition != null)
            {
                string posName = playerBody.Player.PlayerPosition.name.ToUpper();
                if (posName.Contains("G") || posName.Contains("GOALIE"))
                {
                    Debug.Log($"[DodgePuckMod] Detected goalie spawn: {playerBody.Player.Username.Value} at position {posName}");
                    
                    if (helper != null)
                    {
                        helper.StartCoroutine(MonitorAndTeleportGoalie(playerBody));
                    }
                    else
                    {
                        Debug.LogError("[DodgePuckMod] Cannot monitor goalie - helper is null");
                    }
                    return; // Don't enforce center line for goalies
                }
            }
            
            // If spawning during the Playing phase, knock them down immediately
            var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
            if (gameManager != null && gameManager.Phase == GamePhase.Playing)
            {
                if (NetworkManager.Singleton && NetworkManager.Singleton.IsServer)
                {
                    ulong clientId = playerBody.Player.OwnerClientId;
                    PlayerTeam team = playerBody.Player.Team.Value;
                    string playerName = playerBody.Player.Username.Value.ToString();
                    
                    Debug.Log($"[DodgePuckMod] Player {playerName} spawned during play - knocking down and adding to revival queue");
                    
                    // Knock them down
                    playerBody.OnSlip();
                    
                    // Add to suppression set and revival queue
                    SuppressedStandUp.Add(clientId);
                    AddToRevivalQueue(clientId, team, FallReason.PuckHit);
                    
                    // Broadcast message
                    string teamColor = team == PlayerTeam.Blue ? "#0066CCFF" : "#FF0000FF";
                    string msg = $"<b><color={teamColor}>{playerName}</color> spawned and must wait for revival</b>";
                    BroadcastMessage(msg);
                }
            }
            
            // Center line enforcement now handled by FixedUpdate Harmony patch with repulsion
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnPlayerBodySpawned: {ex.Message}");
        }
    }
    
    private void OnPlayerDisconnected(Dictionary<string, object> message)
    {
        try
        {
            if (!isEnabled) return;
            if (!NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) return;
            
            // Get the disconnected client ID
            ulong clientId = (ulong)message["clientId"];
            
            Debug.Log($"[DodgePuckMod] Player {clientId} disconnected - cleaning up revival queue");
            
            // Remove from suppression set
            SuppressedStandUp.Remove(clientId);
            
            // Remove from fallen players
            if (fallenPlayers.ContainsKey(clientId))
            {
                fallenPlayers.Remove(clientId);
            }
            
            // Remove from revival queues for both teams
            foreach (var team in new[] { PlayerTeam.Blue, PlayerTeam.Red })
            {
                if (revivaQueue.ContainsKey(team))
                {
                    // Create a new queue without the disconnected player
                    var oldQueue = revivaQueue[team];
                    var newQueue = new Queue<ulong>();
                    
                    while (oldQueue.Count > 0)
                    {
                        ulong playerId = oldQueue.Dequeue();
                        if (playerId != clientId)
                        {
                            newQueue.Enqueue(playerId);
                        }
                        else
                        {
                            Debug.Log($"[DodgePuckMod] Removed disconnected player {clientId} from {team} revival queue");
                        }
                    }
                    
                    revivaQueue[team] = newQueue;
                }
            }
            
            // Clean up puck shooter tracking
            var pucksToRemove = new List<int>();
            foreach (var kvp in puckLastShooter)
            {
                if (kvp.Value == clientId)
                {
                    pucksToRemove.Add(kvp.Key);
                }
            }
            
            foreach (var puckId in pucksToRemove)
            {
                puckLastShooter.Remove(puckId);
                puckShooterTimestamp.Remove(puckId); // Also remove timestamp
            }
            
            // Clean up kill feed cooldown
            if (lastKillFeedTime.ContainsKey(clientId))
            {
                lastKillFeedTime.Remove(clientId);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnPlayerDisconnected: {ex.Message}");
        }
    }
    
    private System.Collections.IEnumerator MonitorAndTeleportGoalie(PlayerBodyV2 playerBody)
    {
        if (!NetworkManager.Singleton.IsServer) yield break;
        
        // Get the goalie's designated out-of-bounds position
        if (playerBody.Player.PlayerPosition == null)
        {
            Debug.LogError("[DodgePuckMod] Cannot monitor goalie - PlayerPosition is null");
            yield break;
        }
        
        Vector3 goaliePosition = playerBody.Player.PlayerPosition.transform.position;
        Debug.Log($"[DodgePuckMod] Goalie {playerBody.Player.Username.Value} should stay at Z={goaliePosition.z:F2}");
        
        // Freeze the goalie immediately
        playerBody.Server_Freeze();
        
        while (playerBody != null && playerBody.gameObject != null && playerBody.Player != null)
        {
            if (!NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) yield break;
            
            try
            {
                Vector3 currentPos = playerBody.transform.position;
                
                // Check if goalie moved more than 1 unit from their designated position
                if (Vector3.Distance(currentPos, goaliePosition) > 1f)
                {
                    Debug.Log($"[DodgePuckMod] Teleporting goalie {playerBody.Player.Username.Value} back outside arena from Z={currentPos.z:F2} to Z={goaliePosition.z:F2}");
                    
                    // Teleport back
                    playerBody.transform.position = goaliePosition;
                    
                    // Re-freeze
                    playerBody.Server_Freeze();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckMod] Error monitoring goalie: {ex.Message}");
            }
            
            yield return new WaitForSeconds(0.5f); // Check twice per second
        }
    }
    
    private void OnPlayerBodySpawnedForCollision(Dictionary<string, object> message)
    {
        try
        {
            if (!isEnabled) return;
            
            PlayerBodyV2 playerBody = message["playerBody"] as PlayerBodyV2;
            if (playerBody == null || playerBody.Player == null) return;
            
            // Monitor for puck collisions with this player
            Debug.Log($"[DodgePuckMod] Starting collision monitor for {playerBody.Player.Username.Value}");
            
            if (this != null && gameObject != null)
            {
                StartCoroutine(MonitorPlayerPuckCollision(playerBody));
            }
            else
            {
                Debug.LogError("[DodgePuckMod] Cannot start coroutine - MonoBehaviour not attached to GameObject");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnPlayerBodySpawnedForCollision: {ex.Message}\n{ex.StackTrace}");
        }
    }
    
    private void AdjustSpawnPositions()
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            
            // Only adjust once to prevent cumulative offset
            if (positionsAdjusted) return;
            
            var positionManager = NetworkBehaviourSingleton<PlayerPositionManager>.Instance;
            if (positionManager == null) return;
            
            // Store original positions and adjust
            AdjustTeamPositions(positionManager.BluePositions, SPAWN_POSITION_OFFSET);
            AdjustTeamPositions(positionManager.RedPositions, -SPAWN_POSITION_OFFSET);
            
            positionsAdjusted = true;
            Debug.Log($"[DodgePuckMod] Adjusted spawn positions for dodgeball (offset: {SPAWN_POSITION_OFFSET}m)");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error adjusting spawn positions: {ex.Message}");
        }
    }
    
    private void AdjustTeamPositions(List<PlayerPosition> positions, float offset)
    {
        if (positions == null) return;
        
        foreach (var position in positions)
        {
            if (position == null) continue;
            
            // Store original position if not already stored
            if (!originalPositions.ContainsKey(position))
            {
                originalPositions[position] = position.transform.position;
            }
            
            string posName = position.name.ToUpper();
            Vector3 originalPos = originalPositions[position];
            Vector3 newPos = originalPos;
            
            // Move goalies outside the arena and track their positions
            if (posName.Contains("G") || posName.Contains("GOALIE"))
            {
                newPos.z += (offset > 0 ? GOALIE_SPAWN_OFFSET : -GOALIE_SPAWN_OFFSET);
                position.transform.position = newPos;
                Debug.Log($"[DodgePuckMod] Moved goalie {position.name} OUT OF BOUNDS to Z={newPos.z:F2}");
            }
            // Adjust C (Center), LW (Left Wing), RW (Right Wing) positions
            else if (posName.Contains("C") || posName.Contains("LW") || posName.Contains("RW") || 
                     posName.Contains("CENTER") || posName.Contains("LEFT") || posName.Contains("RIGHT"))
            {
                newPos.z += offset;
                position.transform.position = newPos;
                Debug.Log($"[DodgePuckMod] Adjusted {position.name} from Z={originalPos.z:F2} to Z={newPos.z:F2}");
            }
        }
    }
    
    private void RestoreSpawnPositions()
    {
        // Positions will reset on scene reload
        // Could cache and restore if needed
    }
    
    private void SpawnDodgeballPucks()
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            
            var puckManager = NetworkBehaviourSingleton<PuckManager>.Instance;
            if (puckManager == null) return;
            
            // Despawn any existing pucks first
            puckManager.Server_DespawnPucks(false);
            
            // Spawn pucks in a line across the center line (Z=0) - the boundary players can't cross
            // Spread them out across the width of the rink
            Vector3[] puckPositions = new Vector3[]
            {
                new Vector3(-18f, 1f, CENTER_LINE_Z),  // Far far left
                new Vector3(-12f, 1f, CENTER_LINE_Z),  // Far left
                new Vector3(-6f, 1f, CENTER_LINE_Z),   // Left
                new Vector3(-3f, 1f, CENTER_LINE_Z),   // Mid-left
                new Vector3(0f, 1f, CENTER_LINE_Z),    // Center
                new Vector3(3f, 1f, CENTER_LINE_Z),    // Mid-right
                new Vector3(6f, 1f, CENTER_LINE_Z),    // Right
                new Vector3(12f, 1f, CENTER_LINE_Z),   // Far right
                new Vector3(18f, 1f, CENTER_LINE_Z)    // Far far right
            };
            
            foreach (var pos in puckPositions)
            {
                puckManager.Server_SpawnPuck(pos, Quaternion.identity, Vector3.zero, false);
            }
            
            Debug.Log($"[DodgePuckMod] Spawned {puckPositions.Length} pucks in a line at center (Z={CENTER_LINE_Z})");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error spawning dodgeball pucks: {ex.Message}");
        }
    }
    
    private static void CheckWinCondition()
    {
        try
        {
            Debug.Log($"[DodgePuckMod] CheckWinCondition called, IsServer={NetworkManager.Singleton?.IsServer}");
            
            if (!NetworkManager.Singleton.IsServer) return;
            
            var playerManager = NetworkBehaviourSingleton<PlayerManager>.Instance;
            if (playerManager == null)
            {
                Debug.LogWarning($"[DodgePuckMod] PlayerManager is null");
                return;
            }
            
            var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
            if (gameManager == null)
            {
                Debug.LogWarning($"[DodgePuckMod] GameManager is null");
                return;
            }
            if (gameManager.Phase != GamePhase.Playing)
            {
                Debug.Log($"[DodgePuckMod] Game phase is {gameManager.Phase}, not Playing - skipping win check");
                return;
            }
            
            // Count active (not fallen) NON-GOALIE players per team
            int blueActive = 0;
            int redActive = 0;
            int blueTotal = 0;
            int redTotal = 0;
            
            foreach (var player in playerManager.GetPlayers())
            {
                if (player == null || player.PlayerBody == null) continue;
                
                // SKIP GOALIES - they don't count for elimination
                if (player.PlayerPosition != null)
                {
                    string posName = player.PlayerPosition.name.ToUpper();
                    if (posName.Contains("G") || posName.Contains("GOALIE"))
                    {
                        Debug.Log($"[DodgePuckMod] Skipping goalie: {player.Username.Value} (position: {posName})");
                        continue; // Skip goalies
                    }
                }
                
                ulong clientId = player.OwnerClientId;
                PlayerTeam team = player.Team.Value;
                
                // Count total non-goalie players
                if (team == PlayerTeam.Blue) blueTotal++;
                else if (team == PlayerTeam.Red) redTotal++;
                
                // Only count puck/offside knockdowns for elimination
                bool isFallen = fallenPlayers.ContainsKey(clientId) && 
                               (fallenPlayers[clientId] == FallReason.PuckHit || 
                                fallenPlayers[clientId] == FallReason.CenterOffside ||
                                fallenPlayers[clientId] == FallReason.DefensiveOffside);
                
                Debug.Log($"[DodgePuckMod] Player {player.Username.Value} (clientId={clientId}, team={team}): isFallen={isFallen}, reason={(fallenPlayers.ContainsKey(clientId) ? fallenPlayers[clientId].ToString() : "None")}");
                
                if (!isFallen)
                {
                    if (team == PlayerTeam.Blue)
                        blueActive++;
                    else if (team == PlayerTeam.Red)
                        redActive++;
                }
            }
            
            Debug.Log($"[DodgePuckMod] Active players: Blue={blueActive}/{blueTotal}, Red={redActive}/{redTotal}");
            
            // Check if a team has been eliminated (all non-goalie players are down)
            // IMPORTANT: Only check for elimination if BOTH teams have at least one non-goalie player
            if (blueTotal > 0 && redTotal > 0)
            {
                if (blueActive == 0 && redActive > 0)
                {
                    Debug.Log($"[DodgePuckMod] RED TEAM WINS - All Blue players eliminated!");
                    AwardPoint(PlayerTeam.Red);
                }
                else if (redActive == 0 && blueActive > 0)
                {
                    Debug.Log($"[DodgePuckMod] BLUE TEAM WINS - All Red players eliminated!");
                    AwardPoint(PlayerTeam.Blue);
                }
                else
                {
                    Debug.Log($"[DodgePuckMod] No elimination yet (Blue: {blueActive}/{blueTotal} active, Red: {redActive}/{redTotal} active)");
                }
            }
            else
            {
                Debug.Log($"[DodgePuckMod] Skipping win check - need players on both teams (Blue: {blueTotal}, Red: {redTotal})");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error checking win condition: {ex.Message}");
        }
    }
    
    private void CheckEndOfPeriodWinner()
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            
            // If a point was just awarded by elimination, don't double-count
            if (justAwardedPoint)
            {
                Debug.Log($"[DodgePuckMod] Period ended after elimination - skipping end-of-period scoring");
                justAwardedPoint = false; // Reset flag
                return;
            }
            
            var playerManager = NetworkBehaviourSingleton<PlayerManager>.Instance;
            if (playerManager == null) return;
            
            var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
            if (gameManager == null) return;
            
            Debug.Log($"[DodgePuckMod] Period ended naturally - checking which team has more players standing");
            
            // Count active (not fallen) NON-GOALIE players per team
            int blueActive = 0;
            int redActive = 0;
            int blueTotal = 0;
            int redTotal = 0;
            
            foreach (var player in playerManager.GetPlayers())
            {
                if (player == null || player.PlayerBody == null) continue;
                
                // SKIP GOALIES
                if (player.PlayerPosition != null)
                {
                    string posName = player.PlayerPosition.name.ToUpper();
                    if (posName.Contains("G") || posName.Contains("GOALIE"))
                    {
                        continue;
                    }
                }
                
                ulong clientId = player.OwnerClientId;
                PlayerTeam team = player.Team.Value;
                
                if (team == PlayerTeam.Blue) blueTotal++;
                else if (team == PlayerTeam.Red) redTotal++;
                
                bool isFallen = fallenPlayers.ContainsKey(clientId) && 
                               (fallenPlayers[clientId] == FallReason.PuckHit || 
                                fallenPlayers[clientId] == FallReason.CenterOffside ||
                                fallenPlayers[clientId] == FallReason.DefensiveOffside);
                
                if (!isFallen)
                {
                    if (team == PlayerTeam.Blue)
                        blueActive++;
                    else if (team == PlayerTeam.Red)
                        redActive++;
                }
            }
            
            Debug.Log($"[DodgePuckMod] End of period - Blue: {blueActive}/{blueTotal} standing, Red: {redActive}/{redTotal} standing");
            
            // Award point to team with more players standing
            if (blueTotal > 0 && redTotal > 0)
            {
                if (blueActive > redActive)
                {
                    Debug.Log($"[DodgePuckMod] Blue has more players standing - awarding point");
                    AwardPoint(PlayerTeam.Blue);
                }
                else if (redActive > blueActive)
                {
                    Debug.Log($"[DodgePuckMod] Red has more players standing - awarding point");
                    AwardPoint(PlayerTeam.Red);
                }
                else
                {
                    Debug.Log($"[DodgePuckMod] Tie - no point awarded");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error checking end of period winner: {ex.Message}");
        }
    }
    
    private static void AwardPoint(PlayerTeam winningTeam)
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            
            var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
            if (gameManager == null) return;
            
            // Prevent multiple awards within the same period
            if (pointAwardedThisPeriod)
            {
                Debug.Log("[DodgePuckMod] Point already awarded this period - skipping");
                return;
            }
            pointAwardedThisPeriod = true;

            // Set flag to prevent double-counting if period ends immediately
            justAwardedPoint = true;
            
            // Get current period and score
            int currentPeriod = gameManager.GameState.Value.Period;
            int blueScore = gameManager.GameState.Value.BlueScore;
            int redScore = gameManager.GameState.Value.RedScore;
            
            // Award point to winning team (increment goal count)
            if (winningTeam == PlayerTeam.Blue)
            {
                blueScore++;
                Debug.Log($"[DodgePuckMod] 🔵 BLUE TEAM WINS ROUND! Score: Blue {blueScore} - Red {redScore}");
                // Update score without changing phase - this updates the scoreboard
                gameManager.Server_UpdateGameState(null, null, null, blueScore, null);
            }
            else if (winningTeam == PlayerTeam.Red)
            {
                redScore++;
                Debug.Log($"[DodgePuckMod] 🔴 RED TEAM WINS ROUND! Score: Blue {blueScore} - Red {redScore}");
                // Update score without changing phase - this updates the scoreboard
                gameManager.Server_UpdateGameState(null, null, null, null, redScore);
            }
            
            // Broadcast the round win message
            string teamColor = winningTeam == PlayerTeam.Blue ? "#0066CCFF" : "#FF0000FF";
            string teamName = winningTeam == PlayerTeam.Blue ? "BLUE" : "RED";
            string message = $"<b><color={teamColor}>{teamName} TEAM</color> wins the round! Score: Blue {blueScore} - Red {redScore}</b>";
            BroadcastMessage(message);
            
            // Check if a team has reached 10 points - GAME OVER!
            // Use the incremented local values since game state may not be updated yet
            if (blueScore >= 10 || redScore >= 10)
            {
                string winnerTeam = blueScore >= 10 ? "BLUE" : "RED";
                string winnerColor = blueScore >= 10 ? "#0066CCFF" : "#FF0000FF";
                string gameOverMsg = $"<b><size=20><color={winnerColor}>{winnerTeam} TEAM WINS THE GAME!</color></size></b>";
                BroadcastMessage(gameOverMsg);
                Debug.Log($"[DodgePuckMod] 🏆 {winnerTeam} TEAM WINS THE GAME! Final Score: Blue {blueScore} - Red {redScore}");
                
                // End the game
                gameManager.Server_SetPhase(GamePhase.GameOver, -1);
                justAwardedPoint = false; // Reset flag
                return; // Don't end period, game is over
            }
            
            // End the period and start the next one after a delay
            Debug.Log($"[DodgePuckMod] Attempting to end period - Instance={(Instance != null ? "exists" : "NULL")}, helper={(Instance?.helper != null ? "exists" : "NULL")}");
            
            if (Instance != null && Instance.helper != null)
            {
                Debug.Log($"[DodgePuckMod] Starting DelayedPeriodEnd coroutine");
                Instance.helper.StartCoroutine(Instance.DelayedPeriodEnd());
            }
            else
            {
                Debug.LogWarning($"[DodgePuckMod] Cannot start coroutine - Instance or helper is null. Ending period immediately.");
                // Fallback: End period immediately without delay
                gameManager.Server_SetPhase(GamePhase.PeriodOver, -1);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error awarding point: {ex.Message}");
        }
    }
    
    private System.Collections.IEnumerator DelayedPeriodEnd()
    {
        // Wait a few seconds to show the score
        yield return new WaitForSeconds(5f);
        
        try
        {
            if (!NetworkManager.Singleton.IsServer) yield break;
            
            var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
            if (gameManager == null) yield break;
            
            // End the current period - this will automatically start the next period or end the game
            Debug.Log("[DodgePuckMod] Ending period due to team elimination");
            gameManager.Server_SetPhase(GamePhase.PeriodOver, -1);
            
            // The game will handle transitioning to the next period or ending the game
            // If there are more periods, it will go to Intermission → FaceOff → Playing
            // If the game is over, it will go to GameOver phase
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in delayed period end: {ex.Message}");
        }
    }
    
    private void ResetFallenPlayers()
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            
            var playerManager = NetworkBehaviourSingleton<PlayerManager>.Instance;
            if (playerManager == null) return;
            
            // Unfreeze all players
            foreach (var player in playerManager.GetPlayers())
            {
                if (player == null || player.PlayerBody == null) continue;
                player.PlayerBody.Server_Unfreeze();
            }
            
            // CRITICAL: Clear the SuppressedStandUp HashSet so players can stand up
            int suppressedCount = SuppressedStandUp.Count;
            SuppressedStandUp.Clear();
            
            // Clear fallen state
            fallenPlayers.Clear();
            revivaQueue[PlayerTeam.Blue].Clear();
            revivaQueue[PlayerTeam.Red].Clear();
            
            Debug.Log($"[DodgePuckMod] Reset all fallen players (cleared {suppressedCount} suppressed players)");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error resetting fallen players: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Revive one player from the team when a puck enters the goal
    /// This should be hooked into the Goal's OnPuckEnterGoal event
    /// </summary>
    public void OnPuckEnterGoal(Goal goal, Puck puck)
    {
        try
        {
            if (!isEnabled || !NetworkManager.Singleton.IsServer) return;
            
            // Determine which team's goal was scored on (defensive team)
            PlayerTeam defensiveTeam = DetermineGoalTeam(goal);
            
            if (defensiveTeam == PlayerTeam.None) return;
            
            // The team that scored is the OPPOSITE of the defensive team
            PlayerTeam scoringTeam = defensiveTeam == PlayerTeam.Blue ? PlayerTeam.Red : PlayerTeam.Blue;
            
            Debug.Log($"[DodgePuckMod] Goal scored! {scoringTeam} scored on {defensiveTeam}'s goal");
            
            // Get team colors
            string scoringTeamColor = scoringTeam == PlayerTeam.Blue ? "#0066CCFF" : "#FF0000FF";
            string scoringTeamName = $"<color={scoringTeamColor}><b>{scoringTeam.ToString().ToUpper()}</b></color>";
            
            // Revive one player from the SCORING team
            if (revivaQueue[scoringTeam].Count > 0)
            {
                ulong clientId = revivaQueue[scoringTeam].Dequeue();
                
                // Get player info for the message
                var playerManager = NetworkBehaviourSingleton<PlayerManager>.Instance;
                Player player = playerManager?.GetPlayerByClientId(clientId);
                string playerName = player != null ? player.Username.Value.ToString() : "Unknown";
                
                // Apply team color to player name
                string coloredPlayerName = $"<color={scoringTeamColor}><b>{playerName}</b></color>";
                
                RevivePlayer(clientId);
                
                // Broadcast revival message with team colors
                string message = $"<b>{scoringTeamName} scored! {coloredPlayerName} has been revived!</b>";
                BroadcastMessage(message);
            }
            else
            {
                // No one to revive
                string message = $"<b>{scoringTeamName} scored! No players revived.</b>";
                BroadcastMessage(message);
                Debug.Log($"[DodgePuckMod] No players in {scoringTeam} revival queue to revive");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnPuckEnterGoal: {ex.Message}");
        }
    }
    
    private PlayerTeam DetermineGoalTeam(Goal goal)
    {
        // Determine which team the goal belongs to based on position or name
        if (goal.transform.position.z > 0)
            return PlayerTeam.Red; // Red team's goal is on positive Z
        else
            return PlayerTeam.Blue; // Blue team's goal is on negative Z
    }
    
    private void RevivePlayer(ulong clientId)
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            
            var playerManager = NetworkBehaviourSingleton<PlayerManager>.Instance;
            if (playerManager == null) return;
            
            Player player = playerManager.GetPlayerByClientId(clientId);
            if (player == null || player.PlayerBody == null) return;
            
            // Mark as not fallen FIRST - this allows OnStandUp to proceed
            fallenPlayers[clientId] = FallReason.None;
            
            // Remove from suppression set
            SuppressedStandUp.Remove(clientId);
            
            // NOW restore balance - the patch will allow it since we removed from suppression
            player.PlayerBody.OnStandUp();
            
            Debug.Log($"[DodgePuckMod] ✅ Revived player {player.Username.Value} - stood up and ready to play!");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error reviving player: {ex.Message}");
        }
    }
    
    private void RespawnPuckAtCenter(Puck puck)
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            
            var puckManager = NetworkBehaviourSingleton<PuckManager>.Instance;
            if (puckManager == null) return;
            
            // Despawn the puck that entered goal
            puckManager.Server_DespawnPuck(puck);
            
            // Spawn a new puck at center ice
            Vector3 centerPosition = new Vector3(0f, 1f, 0f);
            puckManager.Server_SpawnPuck(centerPosition, Quaternion.identity, Vector3.zero, false);
            
            Debug.Log("[DodgePuckMod] Respawned puck at center after goal");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error respawning puck: {ex.Message}");
        }
    }
    
    private static new void BroadcastMessage(string message)
    {
        try
        {
            if (!NetworkManager.Singleton.IsServer) return;
            
            // Use UIChat to broadcast server messages
            var uiChat = NetworkBehaviourSingleton<UIChat>.Instance;
            if (uiChat != null)
            {
                uiChat.Server_SendSystemChatMessage(message);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error broadcasting message: {ex.Message}");
        }
    }
    
    // Public static version for Harmony patches to call
    public static void SendKillFeed(string message)
    {
        BroadcastMessage(message);
    }
    
    private string GetTeamColoredName(PlayerTeam team)
    {
        // Use the same color scheme as the base game
        if (team == PlayerTeam.Blue)
            return "<color=#0080ff>Blue</color>"; // Blue team color
        else if (team == PlayerTeam.Red)
            return "<color=#CE1126>Red</color>"; // Red team color
        return team.ToString();
    }
    

/// <summary>
/// Harmony patch to suppress the base game's goal scoring system.
/// Returns false to prevent the original method from executing.
/// </summary>
[HarmonyPatch(typeof(GameManagerController), "Event_Server_OnPuckEnterTeamGoal")]
public class PatchGoalScoring
{
    [HarmonyPrefix]
    public static bool Prefix()
    {
        Debug.Log("[DodgePuckMod] Intercepted goal - base game scoring suppressed");
        // Return false to prevent the original method from executing
        return false;
    }
}

/// <summary>
/// Harmony patch to detect puck-player collisions and knock down players
/// Based on the PuckTackles reference implementation
/// </summary>
[HarmonyPatch(typeof(PlayerBodyV2), "OnCollisionEnter")]
public class PatchPuckCollision
{
    private static readonly FieldInfo _tackleForceMultiplierField = typeof(PlayerBodyV2)
        .GetField("tackleForceMultiplier", BindingFlags.Instance | BindingFlags.NonPublic);
    
    private static readonly FieldInfo _tackleBounceMaximumMagnitudeField = typeof(PlayerBodyV2)
        .GetField("tackleBounceMaximumMagnitude", BindingFlags.Instance | BindingFlags.NonPublic);
    
    [HarmonyPrefix]
    public static bool Prefix(PlayerBodyV2 __instance, Collision collision)
    {
        try
        {
            bool isServer = NetworkManager.Singleton && NetworkManager.Singleton.IsServer;
            Debug.Log($"[DodgePuckMod] PatchPuckCollision: IsServer={isServer}");
            
            if (!isServer) return true;
            
            // Check if it's a puck collision
            Puck puck = collision.gameObject.GetComponent<Puck>();
            if (puck == null) return true; // Not a puck, continue with original collision handling
            
            // ALLOW HITTING FALLEN PLAYERS - they can be hit multiple times!
            // (removed HasSlipped/HasFallen check)
            
            // Get collision force and puck speed
            float collisionForce = Utils.GetCollisionForce(collision);
            float puckSpeed = puck != null ? puck.PredictedSpeed : 0f;

            // Allow either a sufficiently fast puck OR a collision force above a modest threshold
            const float PUCK_SPEED_THRESHOLD = 1f;
            const float COLLISION_FORCE_THRESHOLD = 1f;
            if (puckSpeed < PUCK_SPEED_THRESHOLD && collisionForce < COLLISION_FORCE_THRESHOLD) return true;
            
            // Get private fields using reflection
            float tackleBounceMaximumMagnitude = (float)_tackleBounceMaximumMagnitudeField.GetValue(__instance);
            float tackleForceMultiplier = (float)_tackleForceMultiplierField.GetValue(__instance);
            
            // KNOCK DOWN THE PLAYER using the game's own tackle mechanics!
            __instance.OnSlip();
            Vector3 vector = Vector3.ClampMagnitude(collision.relativeVelocity, tackleBounceMaximumMagnitude);
            __instance.Rigidbody.AddForceAtPosition(vector * tackleForceMultiplier,
                __instance.Rigidbody.worldCenterOfMass + __instance.transform.up * 0.5f,
                ForceMode.VelocityChange);

            Debug.Log($"[DodgePuckMod] Player {__instance.Player.Username.Value} hit by puck (speed={puckSpeed:F2}, force={collisionForce:F2}) - KNOCKED DOWN!");

            // CRITICAL: Add to static suppression set immediately, even if Instance is null
            if (__instance.Player != null)
            {
                ulong playerId = __instance.Player.OwnerClientId;
                PlayerTeam team = __instance.Player.Team.Value;
                string victimName = __instance.Player.Username.Value.ToString();
                
                // Check if player is already knocked down (in revival queue)
                bool alreadyKnockedDown = DodgePuckMod.SuppressedStandUp.Contains(playerId);
                
                if (!alreadyKnockedDown)
                {
                    DodgePuckMod.SuppressedStandUp.Add(playerId);
                    Debug.Log($"[DodgePuckMod] Added player {playerId} to SuppressedStandUp (puck hit)");
                    
                    // Add to revival queue using static method
                    DodgePuckMod.AddToRevivalQueue(playerId, team, FallReason.PuckHit);
                    
                    // KILL FEED: Show who got hit by puck (with shooter attribution if available)
                    float now = Time.time;
                    if (!DodgePuckMod.lastKillFeedTime.ContainsKey(playerId) || now - DodgePuckMod.lastKillFeedTime[playerId] > DodgePuckMod.KILL_FEED_COOLDOWN)
                    {
                        DodgePuckMod.lastKillFeedTime[playerId] = now;
                        string teamColor = team == PlayerTeam.Blue ? "#0066CCFF" : "#FF0000FF";
                        
                        // Check if we know who shot this puck
                        int puckId = puck.GetInstanceID();
                        if (DodgePuckMod.puckLastShooter.ContainsKey(puckId))
                        {
                            ulong shooterId = DodgePuckMod.puckLastShooter[puckId];
                            var playerManager = NetworkBehaviourSingleton<PlayerManager>.Instance;
                            Player shooter = playerManager?.GetPlayerByClientId(shooterId);
                            
                            if (shooter != null)
                            {
                                string shooterName = shooter.Username.Value.ToString();
                                PlayerTeam shooterTeam = shooter.Team.Value;
                                string shooterColor = shooterTeam == PlayerTeam.Blue ? "#0066CCFF" : "#FF0000FF";
                                
                                string killfeedMsg = $"☠ <b><color={shooterColor}>{shooterName}</color> eliminated <color={teamColor}>{victimName}</color></b>";
                                DodgePuckMod.SendKillFeed(killfeedMsg);
                            }
                            else
                            {
                                // Shooter not found, use generic message
                                string killfeedMsg = $"☠ <b><color={teamColor}>{victimName}</color> was eliminated by a ball</b>";
                                DodgePuckMod.SendKillFeed(killfeedMsg);
                            }
                        }
                        else
                        {
                            // No shooter tracked for this puck
                            string killfeedMsg = $"☠ <b><color={teamColor}>{victimName}</color> was eliminated by a ball</b>";
                            DodgePuckMod.SendKillFeed(killfeedMsg);
                        }
                    }
                }
            }

            // Do not freeze immediately; the player should visibly fall. We prevent standup via the fallen flag.
            return false; // Skip original collision handling for puck hits
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in puck collision patch: {ex.Message}\n{ex.StackTrace}");
            return true;
        }
    }
}

/// <summary>
/// Harmony patch to prevent auto-recovery after puck/offside knockdowns
/// Patches OnFall() to kill the balance recovery tween for puck/offside knockdowns
/// </summary>
[HarmonyPatch(typeof(PlayerBodyV2), "OnFall")]
public class PatchPreventAutoRecovery
{
    [HarmonyPrefix]
    public static bool Prefix(PlayerBodyV2 __instance)
    {
        try
        {
            if (__instance.Player == null) return true;
            
            ulong clientId = __instance.Player.OwnerClientId;
            var modInstance = DodgePuckMod.Instance;
            
            if (modInstance == null) return true; // Suppression handled by SuppressedStandUp HashSet
            
            bool isFallen = modInstance.IsPlayerFallen(clientId);
            Debug.Log($"[DodgePuckMod] OnFall PREFIX called for {__instance.Player.Username.Value}, isFallen={isFallen}, IsServer={NetworkManager.Singleton?.IsServer}");
            
            // If player is marked as fallen by puck/offside, block OnFall completely
            if (isFallen)
            {
                Debug.Log($"[DodgePuckMod] ✋✋✋ BLOCKED OnFall for {__instance.Player.Username.Value}");
                // Manually set fall state without recovery
                __instance.HasSlipped = false;
                __instance.HasFallen = true;
                return false; // Block OnFall
            }
            
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnFall patch: {ex.Message}");
            return true;
        }
    }
}

/// <summary>
/// Patch OnStandUp to prevent standing up - exactly like DashFall mod
/// </summary>
[HarmonyPatch(typeof(PlayerBodyV2), "OnStandUp")]
public class PatchPreventStandUp
{
    [HarmonyPrefix]
    public static bool Prefix(PlayerBodyV2 __instance)
    {
        try
        {
            if (!NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) return true;
            if (__instance.Player == null) return true;
            
            ulong clientId = __instance.Player.OwnerClientId;
            
            // Simple check: is this player in the suppression set?
            if (DodgePuckMod.SuppressedStandUp.Contains(clientId))
            {
                Debug.Log($"[DodgePuckMod] ✋✋✋ BLOCKED OnStandUp for {__instance.Player.Username.Value} - must be revived by goal");
                return false; // Block standup
            }
            
            Debug.Log($"[DodgePuckMod] ✓ Allowing OnStandUp for {__instance.Player.Username.Value}");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnStandUp patch: {ex.Message}");
            return true;
        }
    }
}

/// <summary>
/// Patch OnSlip for debugging
/// </summary>
[HarmonyPatch(typeof(PlayerBodyV2), "OnSlip")]
public class PatchDebugSlip
{
    [HarmonyPrefix]
    public static bool Prefix(PlayerBodyV2 __instance)
    {
        try
        {
            if (__instance.Player == null) return true;
            
            ulong clientId = __instance.Player.OwnerClientId;
            var modInstance = DodgePuckMod.Instance;
            
            if (modInstance == null) return true; // Suppression handled by SuppressedStandUp HashSet
            
            bool isFallen = modInstance.IsPlayerFallen(clientId);
            Debug.Log($"[DodgePuckMod] OnSlip PREFIX called for {__instance.Player.Username.Value}, isFallen={isFallen}, IsServer={NetworkManager.Singleton?.IsServer}");
            
            return true; // Allow OnSlip to proceed
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in OnSlip patch: {ex.Message}");
            return true;
        }
    }
}

/// <summary>
/// Harmony patch to enforce center line boundary - knock down players who cross
/// </summary>
[HarmonyPatch(typeof(PlayerBodyV2), "FixedUpdate")]
public class PatchBoundaryEnforcement
{
    private const float CENTER_LINE_Z = 0f;
    private const float CENTER_LINE_MARGIN = 0.25f; // small deadzone to prevent spam and accidental crossings
    
    private static Dictionary<ulong, float> _lastOffsideTime = new Dictionary<ulong, float>();
    private const float OFFSIDE_COOLDOWN = 2f;

    private static bool _hasLoggedOnce = false;
    
    [HarmonyPostfix]
    public static void Postfix(PlayerBodyV2 __instance)
    {
        try
        {
            if (!NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) return;
            
            var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
            if (gameManager == null || gameManager.Phase != GamePhase.Playing) return;
            
            if (__instance.Player == null) return;
            
            // Log once to confirm this patch is running
            if (!_hasLoggedOnce)
            {
                Debug.Log("[DodgePuckMod] PatchBoundaryEnforcement FixedUpdate is RUNNING");
                _hasLoggedOnce = true;
            }
            
            ulong clientId = __instance.Player.OwnerClientId;
            var modInstance = DodgePuckMod.Instance;
            
            PlayerTeam team = __instance.Player.Team.Value;
            Vector3 position = __instance.transform.position;

            // Compute spawn averages once for offside detection
            float centerZ = CENTER_LINE_Z;
            float avgBlue = float.NaN;
            float avgRed = float.NaN;
            bool blueIsNegativeSide = true;
            try
            {
                var positionManager = NetworkBehaviourSingleton<PlayerPositionManager>.Instance;
                if (positionManager != null)
                {
                    var bluePositions = positionManager.BluePositions;
                    var redPositions = positionManager.RedPositions;
                    if (bluePositions != null && bluePositions.Count > 0 && redPositions != null && redPositions.Count > 0)
                    {
                        avgBlue = bluePositions.Where(p => p != null).Average(p => p.transform.position.z);
                        avgRed = redPositions.Where(p => p != null).Average(p => p.transform.position.z);
                        centerZ = (avgBlue + avgRed) * 0.5f;
                        blueIsNegativeSide = avgBlue < avgRed;
                        
                        // Log positions once to confirm they're valid
                        if (!_hasLoggedOnce)
                        {
                            Debug.Log($"[DodgePuckMod] Position calc: avgBlue={avgBlue:F2}, avgRed={avgRed:F2}, centerZ={centerZ:F2}, blueIsNegativeSide={blueIsNegativeSide}");
                        }
                    }
                }
            }
            catch { }

            // Keep suppressed players in fallen state to prevent OnStandUp from being triggered
            if (DodgePuckMod.SuppressedStandUp.Contains(clientId))
            {
                // Force them to stay fallen - this prevents the base game from calling OnStandUp()
                if (!__instance.HasFallen)
                {
                    __instance.HasFallen = true;
                }
                if (__instance.HasSlipped)
                {
                    __instance.HasSlipped = false;
                }
                
                // Also force balance to 0 to keep them from becoming upright
                if (__instance.KeepUpright.Balance > 0.1f)
                {
                    __instance.KeepUpright.Balance = 0f;
                }
            }

            // Calculate defensive boundaries (used for both fallen and standing players)
            // Declare outside so offside detection can use them
            float defensiveOffset = DodgePuckMod.DEFENSIVE_OFFSIDE_OFFSET;
            float blueDefensiveLine = blueIsNegativeSide ? avgBlue - defensiveOffset : avgBlue + defensiveOffset;
            float redDefensiveLine = blueIsNegativeSide ? avgRed + defensiveOffset : avgRed - defensiveOffset;
            
            // Apply repulsion force to ALL players in offside zones (both fallen and standing)
            // Skip repulsion if we don't have valid spawn positions
            if (!float.IsNaN(avgBlue) && !float.IsNaN(avgRed))
            {
                const float PLAYER_REPULSION_FORCE = 500f; // Increased from 10f to 100f for stronger push
                
                // Log once to show repulsion block is entered
                if (!_hasLoggedOnce)
                {
                    Debug.Log($"[DodgePuckMod] Repulsion code IS ACTIVE for {__instance.Player.Username.Value}");
                }
                
                // Check if in defensive zone and apply repulsion
                if (blueIsNegativeSide)
            {
                if (team == PlayerTeam.Blue && position.z < blueDefensiveLine)
                {
                    // Push Blue forward (positive Z)
                    __instance.Rigidbody.AddForce(Vector3.forward * PLAYER_REPULSION_FORCE, ForceMode.Force);
                    Debug.Log($"[DodgePuckMod] REPULSION: Pushing Blue {__instance.Player.Username.Value} FORWARD from Z={position.z:F2}");
                }
                else if (team == PlayerTeam.Red && position.z > redDefensiveLine)
                {
                    // Push Red backward (negative Z)
                    __instance.Rigidbody.AddForce(Vector3.back * PLAYER_REPULSION_FORCE, ForceMode.Force);
                    Debug.Log($"[DodgePuckMod] REPULSION: Pushing Red {__instance.Player.Username.Value} BACKWARD from Z={position.z:F2}");
                }
            }
            else
            {
                if (team == PlayerTeam.Blue && position.z > blueDefensiveLine)
                {
                    // Push Blue backward (negative Z)
                    __instance.Rigidbody.AddForce(Vector3.back * PLAYER_REPULSION_FORCE, ForceMode.Force);
                }
                else if (team == PlayerTeam.Red && position.z < redDefensiveLine)
                {
                    // Push Red forward (positive Z)
                    __instance.Rigidbody.AddForce(Vector3.forward * PLAYER_REPULSION_FORCE, ForceMode.Force);
                }
            }
            
            // Also check center line and push back
            if (blueIsNegativeSide)
            {
                if (team == PlayerTeam.Blue && position.z > centerZ)
                {
                    __instance.Rigidbody.AddForce(Vector3.back * PLAYER_REPULSION_FORCE, ForceMode.Force);
                    Debug.Log($"[DodgePuckMod] REPULSION: Pushing Blue {__instance.Player.Username.Value} back over center from Z={position.z:F2}");
                }
                else if (team == PlayerTeam.Red && position.z < centerZ)
                {
                    __instance.Rigidbody.AddForce(Vector3.forward * PLAYER_REPULSION_FORCE, ForceMode.Force);
                    Debug.Log($"[DodgePuckMod] REPULSION: Pushing Red {__instance.Player.Username.Value} back over center from Z={position.z:F2}");
                }
            }
            else
            {
                if (team == PlayerTeam.Blue && position.z < centerZ)
                {
                    __instance.Rigidbody.AddForce(Vector3.forward * PLAYER_REPULSION_FORCE, ForceMode.Force);
                }
                else if (team == PlayerTeam.Red && position.z > centerZ)
                {
                    __instance.Rigidbody.AddForce(Vector3.back * PLAYER_REPULSION_FORCE, ForceMode.Force);
                }
            }
            } // Close the NaN check block
            
            // If already fallen, skip knockdown detection (just apply repulsion above)
            if (DodgePuckMod.SuppressedStandUp.Contains(clientId))
            {
                return;
            }
            
            // Check for TWO offside lines:
            // 1. Center line (can't cross into opponent's half)
            // 2. Defensive line (can't retreat too far back)
            bool crossedLine = false;
            string offsideType = "";
            
            // Defensive boundaries already calculated above for repulsion
            
            if (blueIsNegativeSide)
            {
                // Blue team on negative Z side (avgBlue < avgRed)
                if (team == PlayerTeam.Blue)
                {
                    // Offensive: Can't cross center into positive Z
                    if (position.z > centerZ + CENTER_LINE_MARGIN)
                    {
                        crossedLine = true;
                        offsideType = "OFFENSIVE";
                    }
                    // Defensive: Can't go further negative than defensive line
                    if (position.z < blueDefensiveLine)
                    {
                        crossedLine = true;
                        offsideType = "DEFENSIVE";
                        Debug.Log($"[DodgePuckMod] Blue defensive check: posZ={position.z:F2} < blueLine={blueDefensiveLine:F2} (avgBlue={avgBlue:F2} - offset={defensiveOffset})");
                    }
                }
                else if (team == PlayerTeam.Red)
                {
                    // Offensive: Can't cross center into negative Z
                    if (position.z < centerZ - CENTER_LINE_MARGIN)
                    {
                        crossedLine = true;
                        offsideType = "OFFENSIVE";
                    }
                    // Defensive: Can't go further positive than defensive line
                    if (position.z > redDefensiveLine)
                    {
                        crossedLine = true;
                        offsideType = "DEFENSIVE";
                        Debug.Log($"[DodgePuckMod] Red defensive check: posZ={position.z:F2} > redLine={redDefensiveLine:F2} (avgRed={avgRed:F2} + offset={defensiveOffset})");
                    }
                }
            }
            else
            {
                // Blue team on positive Z side (avgBlue > avgRed)
                if (team == PlayerTeam.Blue)
                {
                    // Offensive: Can't cross center into negative Z
                    if (position.z < centerZ - CENTER_LINE_MARGIN)
                    {
                        crossedLine = true;
                        offsideType = "OFFENSIVE";
                    }
                    // Defensive: Can't go further positive than defensive line
                    if (position.z > blueDefensiveLine)
                    {
                        crossedLine = true;
                        offsideType = "DEFENSIVE";
                        Debug.Log($"[DodgePuckMod] Blue defensive check: posZ={position.z:F2} > blueLine={blueDefensiveLine:F2} (avgBlue={avgBlue:F2} + offset={defensiveOffset})");
                    }
                }
                else if (team == PlayerTeam.Red)
                {
                    // Offensive: Can't cross center into positive Z
                    if (position.z > centerZ + CENTER_LINE_MARGIN)
                    {
                        crossedLine = true;
                        offsideType = "OFFENSIVE";
                    }
                    // Defensive: Can't go further negative than defensive line
                    if (position.z < redDefensiveLine)
                    {
                        crossedLine = true;
                        offsideType = "DEFENSIVE";
                        Debug.Log($"[DodgePuckMod] Red defensive check: posZ={position.z:F2} < redLine={redDefensiveLine:F2} (avgRed={avgRed:F2} - offset={defensiveOffset})");
                    }
                }
            }

            if (!crossedLine) return;

            // Apply cooldown to prevent spam
            float now = Time.time;
            if (_lastOffsideTime.ContainsKey(clientId) && now - _lastOffsideTime[clientId] < OFFSIDE_COOLDOWN)
            {
                return;
            }

            _lastOffsideTime[clientId] = now;

            Debug.Log($"[DodgePuckMod] {offsideType} OFFSIDE detected: team={team}, player={__instance.Player.Username.Value}, posZ={position.z:F2}, centerZ={centerZ:F2}, avgBlue={avgBlue:F2}, avgRed={avgRed:F2}");

            // Only process on server
            if (!NetworkManager.Singleton.IsServer)
            {
                Debug.Log($"[DodgePuckMod] Offside detected on client - ignoring (server will handle)");
                return;
            }

            // Add to suppression set and call knockdown based on offside type
            if (__instance.Player != null)
            {
                ulong playerId = __instance.Player.OwnerClientId;
                PlayerTeam playerTeam = __instance.Player.Team.Value;
                DodgePuckMod.SuppressedStandUp.Add(playerId);
                
                // Knock down the player
                __instance.OnSlip();
                
                if (offsideType == "OFFENSIVE")
                {
                    // Center line offside: knock down, add to revival queue
                    DodgePuckMod.AddToRevivalQueue(playerId, playerTeam, FallReason.CenterOffside);
                    Debug.Log($"[DodgePuckMod] CENTER OFFSIDE: Knocked down {__instance.Player.Username.Value} (repulsion will push them back)");
                    
                    // KILL FEED
                    string playerName = __instance.Player.Username.Value.ToString();
                    string teamColor = playerTeam == PlayerTeam.Blue ? "#0066CCFF" : "#FF0000FF";
                    string killfeedMsg = $"☠ <b><color={teamColor}>{playerName}</color> was eliminated for crossing the center line.</b>";
                    DodgePuckMod.SendKillFeed(killfeedMsg);
                }
                else if (offsideType == "DEFENSIVE")
                {
                    // Defensive offside: knock down, add to revival queue
                    DodgePuckMod.AddToRevivalQueue(playerId, playerTeam, FallReason.DefensiveOffside);
                    Debug.Log($"[DodgePuckMod] DEFENSIVE OFFSIDE: Knocked down {__instance.Player.Username.Value} (repulsion will push them out)");
                    
                    // KILL FEED
                    string playerName = __instance.Player.Username.Value.ToString();
                    string teamColor = playerTeam == PlayerTeam.Blue ? "#0066CCFF" : "#FF0000FF";
                    string killfeedMsg = $"☠ <b><color={teamColor}>{playerName}</color> was eliminated for going past the backline.</b>";
                    DodgePuckMod.SendKillFeed(killfeedMsg);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in boundary enforcement patch: {ex.Message}");
        }
    }
}

/// <summary>
/// Repel pucks from defensive zones so players can reach them
/// </summary>
[HarmonyPatch(typeof(Puck), "FixedUpdate")]
public class PatchPuckDefensiveRepulsion
{
    private const float REPULSION_FORCE = 0.5f; // Force to push pucks out
    
    [HarmonyPostfix]
    public static void Postfix(Puck __instance)
    {
        try
        {
            if (!NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) return;
            if (__instance == null || __instance.Rigidbody == null) return;
            
            var gameManager = NetworkBehaviourSingleton<GameManager>.Instance;
            if (gameManager == null || gameManager.Phase != GamePhase.Playing) return;
            
            var positionManager = NetworkBehaviourSingleton<PlayerPositionManager>.Instance;
            if (positionManager == null) return;
            
            // Calculate team zones
            float avgBlue = 0f;
            float avgRed = 0f;
            int blueCount = 0, redCount = 0;
            
            foreach (var pos in positionManager.BluePositions)
            {
                if (pos != null && pos.transform != null)
                {
                    avgBlue += pos.transform.position.z;
                    blueCount++;
                }
            }
            foreach (var pos in positionManager.RedPositions)
            {
                if (pos != null && pos.transform != null)
                {
                    avgRed += pos.transform.position.z;
                    redCount++;
                }
            }
            
            if (blueCount == 0 || redCount == 0) return;
            
            avgBlue /= blueCount;
            avgRed /= redCount;
            
            float defensiveOffset = DodgePuckMod.DEFENSIVE_OFFSIDE_OFFSET;
            float blueDefensiveLine = avgBlue < avgRed ? avgBlue - defensiveOffset : avgBlue + defensiveOffset;
            float redDefensiveLine = avgBlue < avgRed ? avgRed + defensiveOffset : avgRed - defensiveOffset;
            
            Vector3 puckPos = __instance.transform.position;
            
            // Check if puck is in defensive zones
            bool inBlueDefensive = (avgBlue < avgRed && puckPos.z < blueDefensiveLine) || 
                                   (avgBlue > avgRed && puckPos.z > blueDefensiveLine);
            bool inRedDefensive = (avgBlue < avgRed && puckPos.z > redDefensiveLine) || 
                                  (avgBlue > avgRed && puckPos.z < redDefensiveLine);
            
            if (inBlueDefensive)
            {
                // Push puck toward center (away from Blue defensive zone)
                Vector3 pushDirection = avgBlue < avgRed ? Vector3.forward : Vector3.back;
                __instance.Rigidbody.AddForce(pushDirection * REPULSION_FORCE, ForceMode.Force);
            }
            else if (inRedDefensive)
            {
                // Push puck toward center (away from Red defensive zone)
                Vector3 pushDirection = avgRed < avgBlue ? Vector3.forward : Vector3.back;
                __instance.Rigidbody.AddForce(pushDirection * REPULSION_FORCE, ForceMode.Force);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in puck repulsion patch: {ex.Message}");
        }
    }
}

/// <summary>
/// Patch GameManager.Server_UpdateGameState to prevent period from advancing beyond 1
/// This keeps the game in an endless loop of period 1
/// </summary>
[HarmonyPatch(typeof(GameManager), "Server_UpdateGameState")]
public static class PatchGameManagerPeriodLoop
{
    [HarmonyPrefix]
    public static void Prefix(ref int? period)
    {
        try
        {
            // If someone is trying to update the period, force it to stay at 1
            if (period.HasValue && period.Value > 1)
            {
                Debug.Log($"[DodgePuckMod] Blocking period transition from 1 to {period.Value} - keeping at period 1");
                period = 1; // Force it back to period 1
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in period loop patch: {ex.Message}");
        }
    }
}

/// <summary>
/// Patch Puck.OnCollisionEnter to track shooter for kill attribution
/// When a stick touches the puck, record that player as the shooter
/// Only tracks as shooter if the puck is moving fast enough (intentional shot vs deflection)
/// </summary>
[HarmonyPatch(typeof(Puck), "OnCollisionEnter")]
public static class PatchPuckStickCollision
{
    [HarmonyPostfix]
    public static void Postfix(Puck __instance, Collision collision)
    {
        try
        {
            if (!NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) return;
            
            // Check if collision is with a stick
            Stick stick = collision.gameObject.GetComponent<Stick>();
            if (stick == null || stick.Player == null) return;
            
            Player player = stick.Player;
            ulong shooterId = player.OwnerClientId;
            int puckId = __instance.GetInstanceID();
            float puckSpeed = __instance.PredictedSpeed;
            
            // Only update shooter if this is a significant shot (not just a deflection/glance)
            // This ensures deflections don't override the original shooter
            const float SHOOTER_UPDATE_THRESHOLD = 5f; // Must be moving at least 5 m/s to count as a new shot
            
            if (puckSpeed >= SHOOTER_UPDATE_THRESHOLD)
            {
                float now = Time.time;
                
                // Check if shooter was recently set (prevents brief touches from overriding real shooter)
                if (DodgePuckMod.puckShooterTimestamp.ContainsKey(puckId))
                {
                    float timeSinceLastShot = now - DodgePuckMod.puckShooterTimestamp[puckId];
                    
                    // If shooter was set recently (within lock time), don't change it
                    // This prevents self-kill when a player briefly touches a ball fired at them
                    if (timeSinceLastShot < DodgePuckMod.SHOOTER_LOCK_TIME)
                    {
                        // Keep existing shooter - this is likely a deflection/touch
                        Debug.Log($"[PatchPuckStickCollision] Puck {puckId} shooter locked - ignoring touch by {player.Username.Value} (lock expires in {DodgePuckMod.SHOOTER_LOCK_TIME - timeSinceLastShot:F2}s)");
                        return;
                    }
                }
                
                // Update shooter tracking - this player is now the "shooter" for this puck
                DodgePuckMod.puckLastShooter[puckId] = shooterId;
                DodgePuckMod.puckShooterTimestamp[puckId] = now;
                Debug.Log($"[PatchPuckStickCollision] Puck {puckId} shot by {player.Username.Value} at {puckSpeed:F1} m/s");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckMod] Error in puck-stick collision patch: {ex.Message}");
        }
    }
}

/// <summary>
/// Helper MonoBehaviour that can actually run coroutines
/// </summary>
public class DodgePuckHelper : MonoBehaviour
{
    private DodgePuckMod mod;
    
    public void Initialize(DodgePuckMod dodgePuckMod)
    {
        mod = dodgePuckMod;
        Debug.Log("[DodgePuckHelper] Initialized and ready to run coroutines");
    }
    
    public void MonitorPuck(Puck puck)
    {
        if (puck != null)
        {
            StartCoroutine(MonitorPuckCollisionsCoroutine(puck));
        }
    }
    
    private System.Collections.IEnumerator MonitorPuckCollisionsCoroutine(Puck puck)
    {
        if (puck == null || mod == null) yield break;
        
        Debug.Log($"[DodgePuckHelper] Started monitoring puck collisions");
        
        while (puck != null && puck.gameObject != null)
        {
            if (!NetworkManager.Singleton || !NetworkManager.Singleton.IsServer) yield break;
            
            try
            {
                // Check puck-player collisions and boundary violations
                mod.CheckCollisionsAndBoundaries(puck);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DodgePuckHelper] Error in collision check: {ex.Message}");
            }
            
            yield return new WaitForFixedUpdate();
        }
    }
}
}