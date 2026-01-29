using UnityEngine;
using Unity.Netcode;
using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Balls Mod - Transforms pucks into spherical balls!
/// Features:
/// - Replaces puck mesh with sphere primitive
/// - Adjusts colliders to match sphere shape
/// - Scales balls to appropriate size
/// - Compatible with DodgePuck mod for dodgeball gameplay
/// </summary>
public class Balls : MonoBehaviour
{
    public bool isEnabled = false;
    private static Balls instance;
    private Harmony harmony;
    
    // Configuration
    public static float BALL_SCALE = 1.0f; // Size of the ball (can be adjusted with /puckscale)
    private const float BALL_RADIUS = 0.5f; // Radius for sphere collider - matches the mesh
    public static bool BALLS_MODE = true; // Balls mode enabled by default
    
    // Physics material for bouncy balls
    private static PhysicsMaterial bouncyMaterial;
    
    // Sound effects
    private static DodgeBallSounds soundMod;
    
    // Track modified pucks to avoid double-modification
    public static HashSet<int> modifiedPucks = new HashSet<int>();
    
    public static Balls Instance => instance;
    
    public void Enable()
    {
        try
        {
            Debug.Log("[Balls] === Starting OnEnable ===");
            
            instance = this;
            Debug.Log("[Balls] Set instance");
            
            // Create bouncy physics material
            if (bouncyMaterial == null)
            {
                bouncyMaterial = new PhysicsMaterial("BallBounce");
                bouncyMaterial.bounciness = 0.8f; // High bounciness (0-1 range)
                bouncyMaterial.dynamicFriction = 0.3f;
                bouncyMaterial.staticFriction = 0.3f;
                bouncyMaterial.frictionCombine = PhysicsMaterialCombine.Average;
                bouncyMaterial.bounceCombine = PhysicsMaterialCombine.Maximum;
                Debug.Log("[Balls] Created bouncy physics material");
            }
            
            // Initialize sound mod for dodgeball sounds
            try
            {
                soundMod = new DodgeBallSounds();
                soundMod.Enable();
                Debug.Log("[Balls] Sound mod initialized for dodgeball sounds");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Balls] Sound mod initialization failed: {ex.Message}");
            }
            
            // Apply Harmony patches
            try
            {
                Debug.Log("[Balls] Creating Harmony instance");
                harmony = new Harmony("com.balls.mod");
                
                Debug.Log("[Balls] Patching all methods");
                harmony.PatchAll();
                
                Debug.Log("[Balls] Applied Harmony patches for ball transformation");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Balls] Error applying Harmony patches: {ex.Message}\n{ex.StackTrace}");
            }
            
            // Subscribe to puck spawn events to modify them
            try
            {
                var eventManager = MonoBehaviourSingleton<EventManager>.Instance;
                if (eventManager != null)
                {
                    eventManager.AddEventListener("Event_OnPuckSpawned", new Action<Dictionary<string, object>>(OnPuckSpawned));
                    Debug.Log("[Balls] Subscribed to puck spawn events");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Balls] Could not subscribe to events yet: {ex.Message}");
            }
            
            // Patch chat command for /puckscale
            try
            {
                var chatPatch = harmony.Patch(
                    AccessTools.Method(typeof(UIChat), "Client_SendClientChatMessage"),
                    prefix: new HarmonyMethod(typeof(PatchChatCommand), nameof(PatchChatCommand.Prefix))
                );
                Debug.Log("[Balls] Patched chat for /puckscale command");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Balls] Error patching chat: {ex.Message}");
            }
            
            isEnabled = true;
            BALLS_MODE = true; // Re-enable balls mode
            
            // Transform any existing pucks to balls (in case we're re-enabling after disable)
            StartCoroutine(TransformExistingPucks());
            
            Debug.Log("[Balls] === Balls mod enabled successfully ===");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] FATAL ERROR enabling mod: {ex.Message}\n{ex.StackTrace}");
        }
    }
    
    public void Disable()
    {
        try
        {
            Debug.Log("[Balls] Disabling Balls mod");
            
            // Disable balls mode first
            BALLS_MODE = false;
            
            // Restore all balls back to pucks
            int restoredCount = 0;
            try
            {
                var puckManager = NetworkBehaviourSingleton<PuckManager>.Instance;
                if (puckManager != null)
                {
                    var pucks = puckManager.GetPucks(false);
                    if (pucks != null)
                    {
                        Debug.Log($"[Balls] Found {pucks.Count} pucks, {modifiedPucks.Count} are modified as balls");
                        
                        List<int> restoredPucks = new List<int>();
                        foreach (var puck in pucks)
                        {
                            if (puck != null)
                            {
                                int puckId = puck.GetInstanceID();
                                if (modifiedPucks.Contains(puckId))
                                {
                                    RestorePuckFromBall(puck);
                                    restoredPucks.Add(puckId);
                                    restoredCount++;
                                }
                            }
                        }
                        
                        // Remove restored pucks from tracking
                        foreach (int id in restoredPucks)
                        {
                            modifiedPucks.Remove(id);
                        }
                    }
                }
                Debug.Log($"[Balls] Restored {restoredCount} balls to pucks");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Balls] Error restoring pucks: {ex.Message}");
            }
            
            // Unpatch Harmony
            if (harmony != null)
            {
                harmony.UnpatchSelf();
                harmony = null;
                Debug.Log("[Balls] Removed Harmony patches");
            }
            
            // Disable sound mod
            try
            {
                soundMod?.Disable();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Balls] Sound mod disable error: {ex.Message}");
            }
            
            // Unsubscribe from events
            try
            {
                var eventManager = MonoBehaviourSingleton<EventManager>.Instance;
                if (eventManager != null)
                {
                    eventManager.RemoveEventListener("Event_OnPuckSpawned", new Action<Dictionary<string, object>>(OnPuckSpawned));
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Balls] Error unsubscribing from events: {ex.Message}");
            }
            
            // Clear tracking
            modifiedPucks.Clear();
            
            isEnabled = false;
            Debug.Log("[Balls] Balls mod disabled successfully");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error disabling mod: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Restore a ball back to original puck state
    /// </summary>
    private static void RestorePuckFromBall(Puck puck)
    {
        try
        {
            // Remove ball mesh first
            Transform ballMesh = puck.transform.Find("BallMesh");
            if (ballMesh != null)
            {
                // Disable renderer immediately
                MeshRenderer ballRenderer = ballMesh.GetComponent<MeshRenderer>();
                if (ballRenderer != null)
                {
                    ballRenderer.enabled = false;
                }
                
                // Destroy the ball mesh object immediately
                UnityEngine.Object.DestroyImmediate(ballMesh.gameObject);
                Debug.Log($"[Balls] Removed ball mesh from puck {puck.GetInstanceID()}");
            }
            
            // Restore original puck renderers (excluding the ball mesh we just removed)
            MeshRenderer[] renderers = puck.GetComponentsInChildren<MeshRenderer>();
            foreach (var renderer in renderers)
            {
                if (renderer != null && renderer.gameObject != ballMesh?.gameObject)
                {
                    renderer.enabled = true;
                }
            }
            
            // Restore box collider
            SphereCollider sphereCollider = puck.GetComponent<SphereCollider>();
            if (sphereCollider != null)
            {
                UnityEngine.Object.DestroyImmediate(sphereCollider);
                BoxCollider boxCollider = puck.gameObject.AddComponent<BoxCollider>();
                // Default puck collider size
                boxCollider.size = new Vector3(0.5f, 0.08f, 0.5f);
                Debug.Log($"[Balls] Restored box collider on puck {puck.GetInstanceID()}");
            }
            
            Debug.Log($"[Balls] ✅ Restored puck {puck.GetInstanceID()} from ball");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error restoring puck: {ex.Message}");
        }
    }
    
    private void Update()
    {
        // Update ball materials to sync with custom puck skins
        if (!isEnabled || !BALLS_MODE) return;
        
        try
        {
            var puckManager = NetworkBehaviourSingleton<PuckManager>.Instance;
            if (puckManager != null)
            {
                var pucks = puckManager.GetPucks(false);
                if (pucks != null)
                {
                    foreach (var puck in pucks)
                    {
                        if (puck != null && modifiedPucks.Contains(puck.GetInstanceID()))
                        {
                            UpdateBallMaterial(puck);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error in Update: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Transform any existing pucks when mod is enabled/re-enabled
    /// </summary>
    private IEnumerator TransformExistingPucks()
    {
        // Wait a bit for scene to initialize
        yield return new WaitForSeconds(0.5f);
        
        try
        {
            var puckManager = NetworkBehaviourSingleton<PuckManager>.Instance;
            if (puckManager != null)
            {
                var pucks = puckManager.GetPucks(false);
                if (pucks != null && pucks.Count > 0)
                {
                    Debug.Log($"[Balls] Found {pucks.Count} existing pucks, transforming to balls");
                    foreach (var puck in pucks)
                    {
                        if (puck != null && BALLS_MODE)
                        {
                            TransformPuckToBall(puck);
                        }
                    }
                }
                else
                {
                    Debug.Log("[Balls] No existing pucks found to transform");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[Balls] Error transforming existing pucks: {ex.Message}");
        }
    }
    
    private void OnPuckSpawned(Dictionary<string, object> message)
    {
        try
        {
            if (!isEnabled) return;
            
            Puck puck = message["puck"] as Puck;
            if (puck == null)
            {
                Debug.LogWarning("[Balls] OnPuckSpawned: puck is null!");
                return;
            }
            
            // Only transform if balls mode is enabled
            if (BALLS_MODE)
            {
                Debug.Log($"[Balls] Puck spawned - transforming to ball!");
                TransformPuckToBall(puck);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error in OnPuckSpawned: {ex.Message}\n{ex.StackTrace}");
        }
    }
    
    /// <summary>
    /// Transform a puck into a ball by replacing its mesh and collider
    /// </summary>
    public static void TransformPuckToBall(Puck puck)
    {
        try
        {
            if (puck == null) return;
            
            int puckId = puck.GetInstanceID();
            
            // Check if already modified
            if (modifiedPucks.Contains(puckId))
            {
                Debug.Log($"[Balls] Puck {puckId} already modified - skipping");
                return;
            }
            
            Debug.Log($"[Balls] Transforming puck {puckId} into a ball!");
            
            // First, get the puck's original material - look for the MAIN mesh, not shadows
            Material puckMaterial = null;
            MeshRenderer[] originalRenderers = puck.GetComponentsInChildren<MeshRenderer>();
            foreach (var renderer in originalRenderers)
            {
                if (renderer != null && renderer.sharedMaterial != null)
                {
                    // Skip shadow materials - we want the actual puck texture
                    if (!renderer.sharedMaterial.name.Contains("Shadow") && 
                        !renderer.sharedMaterial.name.Contains("shadow") &&
                        renderer.sharedMaterial.mainTexture != null)
                    {
                        puckMaterial = renderer.sharedMaterial;
                        Debug.Log($"[Balls] Found puck material: {puckMaterial.name}, texture: {puckMaterial.mainTexture?.name}");
                        break;
                    }
                }
            }
            
            // Fallback: if we didn't find a textured material, take the first one
            if (puckMaterial == null)
            {
                foreach (var renderer in originalRenderers)
                {
                    if (renderer != null && renderer.sharedMaterial != null)
                    {
                        puckMaterial = renderer.sharedMaterial;
                        Debug.Log($"[Balls] Using fallback material: {puckMaterial.name}");
                        break;
                    }
                }
            }
            
            // Get or create a child GameObject for the sphere mesh
            Transform sphereTransform = puck.transform.Find("BallMesh");
            GameObject sphereObject;
            
            if (sphereTransform == null)
            {
                // Create new sphere object
                sphereObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphereObject.name = "BallMesh";
                sphereObject.transform.SetParent(puck.transform, false);
                sphereObject.transform.localPosition = Vector3.zero;
                sphereObject.transform.localRotation = Quaternion.identity;
                sphereObject.transform.localScale = Vector3.one * (BALL_SCALE * 0.5f); // Apply 0.5 multiplier
                
                Debug.Log($"[Balls] Created sphere primitive for puck {puckId}");
                
                // Remove the primitive's collider (we'll use the puck's existing collider)
                Collider primitiveCollider = sphereObject.GetComponent<Collider>();
                if (primitiveCollider != null)
                {
                    UnityEngine.Object.Destroy(primitiveCollider);
                }
                
                // Apply the puck's material to the sphere
                if (puckMaterial != null)
                {
                    MeshRenderer tempRenderer = sphereObject.GetComponent<MeshRenderer>();
                    if (tempRenderer != null)
                    {
                        // Create a new material instance to avoid conflicts
                        tempRenderer.material = new Material(puckMaterial);
                        tempRenderer.enabled = true;
                        tempRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                        Debug.Log($"[Balls] Applied puck material to sphere");
                    }
                }
            }
            else
            {
                sphereObject = sphereTransform.gameObject;
                Debug.Log($"[Balls] Found existing BallMesh for puck {puckId}");
            }
            
            // Hide original puck mesh renderers (but NOT the sphere)
            MeshRenderer sphereRenderer = sphereObject.GetComponent<MeshRenderer>();
            foreach (var renderer in originalRenderers)
            {
                // Don't hide the sphere we just created
                if (renderer != sphereRenderer && renderer.gameObject != sphereObject)
                {
                    renderer.enabled = false;
                }
            }
            
            // Make absolutely sure the sphere renderer is visible and has material
            if (sphereRenderer != null)
            {
                sphereRenderer.enabled = true;
                
                // Make sure material is set
                if (sphereRenderer.material == null && puckMaterial != null)
                {
                    sphereRenderer.material = new Material(puckMaterial);
                }
                
                sphereRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                Debug.Log($"[Balls] Sphere renderer enabled, material: {sphereRenderer.material?.name}");
            }
            
            // Modify the puck's collider to be spherical
            // Only modify collider on server to ensure proper physics sync
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer)
            {
                // Try to find and modify existing collider
                BoxCollider boxCollider = puck.GetComponent<BoxCollider>();
                if (boxCollider != null)
                {
                    // Replace BoxCollider with SphereCollider
                    UnityEngine.Object.Destroy(boxCollider);
                    SphereCollider sphereCollider = puck.gameObject.AddComponent<SphereCollider>();
                    sphereCollider.radius = BALL_RADIUS * (BALL_SCALE * 0.5f); // Match the visual size with 0.5 multiplier
                    sphereCollider.material = bouncyMaterial; // Apply bouncy physics material
                    sphereCollider.isTrigger = false; // Physical collision
                    
                    Debug.Log($"[Balls] Replaced BoxCollider with SphereCollider (radius={sphereCollider.radius})");
                }
                else
                {
                    // Check if already has SphereCollider
                    SphereCollider existingSphere = puck.GetComponent<SphereCollider>();
                    if (existingSphere == null)
                    {
                        SphereCollider sphereCollider = puck.gameObject.AddComponent<SphereCollider>();
                        sphereCollider.radius = BALL_RADIUS * (BALL_SCALE * 0.5f); // Match the visual size with 0.5 multiplier
                        sphereCollider.material = bouncyMaterial; // Apply bouncy physics material
                        sphereCollider.isTrigger = false;
                        
                        Debug.Log($"[Balls] Added SphereCollider (radius={sphereCollider.radius})");
                    }
                    else
                    {
                        // Update existing sphere collider radius
                        existingSphere.radius = BALL_RADIUS * (BALL_SCALE * 0.5f); // Apply 0.5 multiplier
                        existingSphere.material = bouncyMaterial;
                        Debug.Log($"[Balls] Updated SphereCollider radius to {existingSphere.radius}");
                    }
                }
            }
            else
            {
                Debug.Log("[Balls] Skipping collider modification on client (server handles physics)");
            }
            
            // Mark as modified
            modifiedPucks.Add(puckId);
            
            Debug.Log($"[Balls] ✅ Successfully transformed puck {puckId} into a BALL!");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error transforming puck to ball: {ex.Message}\n{ex.StackTrace}");
        }
    }
    
    /// <summary>
    /// Update ball material to match current puck material (for custom skins)
    /// </summary>
    private static void UpdateBallMaterial(Puck puck)
    {
        try
        {
            Transform ballMesh = puck.transform.Find("BallMesh");
            if (ballMesh == null) return;
            
            MeshRenderer ballRenderer = ballMesh.GetComponent<MeshRenderer>();
            if (ballRenderer == null) return;
            
            // Get current puck material
            Material currentPuckMaterial = null;
            MeshRenderer[] puckRenderers = puck.GetComponentsInChildren<MeshRenderer>();
            foreach (var renderer in puckRenderers)
            {
                // Skip the ball mesh itself and shadow materials
                if (renderer.gameObject == ballMesh.gameObject) continue;
                if (renderer.sharedMaterial == null) continue;
                if (renderer.sharedMaterial.name.Contains("Shadow") || renderer.sharedMaterial.name.Contains("shadow")) continue;
                if (renderer.sharedMaterial.mainTexture == null) continue;
                
                currentPuckMaterial = renderer.sharedMaterial;
                break;
            }
            
            // Update ball material if puck material changed
            if (currentPuckMaterial != null)
            {
                // Check if material actually changed
                if (ballRenderer.sharedMaterial == null || 
                    ballRenderer.sharedMaterial.mainTexture != currentPuckMaterial.mainTexture)
                {
                    ballRenderer.material = new Material(currentPuckMaterial);
                }
            }
        }
        catch (Exception)
        {
            // Silent fail - this runs every frame
        }
    }
}

/// <summary>
/// Harmony patch to play dodgeball bounce sounds when balls collide
/// </summary>
[HarmonyPatch(typeof(Puck), "OnDeferredCollision", typeof(GameObject), typeof(float))]
public static class PatchBallBounceSound
{
    // Sound throttling - prevent spam
    private static Dictionary<int, float> lastSoundTime = new Dictionary<int, float>();
    private const float MIN_SOUND_INTERVAL = 0.1f; // Minimum 100ms between sounds per ball
    
    [HarmonyPrefix]
    public static bool Prefix(GameObject gameObject, float force, Puck __instance)
    {
        try
        {
            // Only play sounds for balls, not regular pucks
            if (!Balls.BALLS_MODE) return true;
            
            // Check if this puck is a ball
            int puckId = __instance.GetInstanceID();
            if (!Balls.modifiedPucks.Contains(puckId)) return true;
            
            // Check if hit sounds are enabled - if disabled, let original game sounds play
            var config = DodgePuckConfigManager.LoadClientConfig();
            if (!config.EnableHitSounds) return true; // Let original puck sounds play
            
            // Throttle sounds to prevent spam/lag
            float currentTime = Time.time;
            if (lastSoundTime.TryGetValue(puckId, out float lastTime))
            {
                if (currentTime - lastTime < MIN_SOUND_INTERVAL)
                {
                    return true; // Too soon, skip sound
                }
            }
            
            if (!gameObject) return true;
            
            string layer = LayerMask.LayerToName(gameObject.layer);
            var pos = __instance.transform.position;
            
            // Check if colliding with another puck (ball-on-ball collision)
            Puck otherPuck = gameObject.GetComponent<Puck>();
            if (otherPuck != null && Balls.modifiedPucks.Contains(otherPuck.GetInstanceID()))
            {
                // Ball-on-ball collision
                if (force >= 2f)
                {
                    string soundFile = force >= 6f ? "Dodgeball Hit.mp3" : "dodgeball sound.mp3";
                    float volume = Mathf.Clamp01(force / 20f) * 0.5f;
                    DodgeBallSounds.Broadcast(soundFile, pos, volume);
                    lastSoundTime[puckId] = currentTime;
                    return false;
                }
                return true;
            }
            
            // Play sound based on force - soft bounce or hard hit
            if (layer == "Ice" || layer == "Boards" || layer == "Stick")
            {
                string soundFile;
                float volume;
                
                if (force >= 3f) // Hard bounce (easier threshold, quieter volume)
                {
                    soundFile = "Dodgeball Hit.mp3";
                    volume = Mathf.Clamp01(force / 25f) * 0.6f; // Quieter
                }
                else if (force >= 0.5f) // Soft bounce
                {
                    soundFile = "dodgeball sound.mp3";
                    volume = Mathf.Clamp01(force / 15f) * 0.7f;
                }
                else
                {
                    return true; // Too quiet, skip
                }
                
                // Broadcast sound to all clients
                DodgeBallSounds.Broadcast(soundFile, pos, volume);
                lastSoundTime[puckId] = currentTime;
                
                return false; // Suppress original puck sound
            }
            
            return true; // Allow other sounds
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error in bounce sound patch: {ex.Message}");
            return true;
        }
    }
}

/// <summary>
/// Chat command patch to handle /puckscale command
/// </summary>
[HarmonyPatch(typeof(UIChat), "Client_SendClientChatMessage")]
public static class PatchChatCommand
{
    [HarmonyPrefix]
    public static bool Prefix(string message)
    {
        try
        {
            // Handle /balls command
            if (message.Trim().ToLower() == "/balls")
            {
                Balls.BALLS_MODE = true;
                Debug.Log("[Balls] Balls mode enabled! Spawning new pucks will create balls.");
                
                // Transform all existing pucks to balls
                if (NetworkManager.Singleton && NetworkManager.Singleton.IsServer)
                {
                    var puckManager = NetworkBehaviourSingleton<PuckManager>.Instance;
                    if (puckManager != null)
                    {
                        var pucks = puckManager.GetPucks(false);
                        if (pucks != null)
                        {
                            foreach (var puck in pucks)
                            {
                                if (puck != null)
                                {
                                    Balls.TransformPuckToBall(puck);
                                }
                            }
                        }
                    }
                }
                
                return false; // Suppress the chat message
            }
            
            // Handle /puckscale command
            if (message.StartsWith("/puckscale"))
            {
                string[] parts = message.Split(' ');
                if (parts.Length >= 2 && float.TryParse(parts[1], out float scale))
                {
                    if (scale <= 0 || scale > 10)
                    {
                        Debug.LogWarning("[Balls] Scale must be between 0 and 10");
                        return false;
                    }
                    
                    Balls.BALL_SCALE = scale;
                    Debug.Log($"[Balls] Set puck/ball scale to {scale}");
                    
                    // Update all existing pucks/balls
                    if (NetworkManager.Singleton && NetworkManager.Singleton.IsServer)
                    {
                        var puckManager = NetworkBehaviourSingleton<PuckManager>.Instance;
                        if (puckManager != null)
                        {
                            var pucks = puckManager.GetPucks(false);
                            if (pucks != null)
                            {
                                foreach (var puck in pucks)
                                {
                                    if (puck != null)
                                    {
                                        if (Balls.BALLS_MODE)
                                        {
                                            UpdateBallScale(puck, scale);
                                        }
                                    }
                                }
                            }
                        }
                    }
                    
                    return false; // Suppress the chat message
                }
                else
                {
                    Debug.LogWarning("[Balls] Usage: /puckscale <number>");
                    return false;
                }
            }
            
            return true; // Allow other chat messages
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error in chat command: {ex.Message}");
            return true;
        }
    }
    
    private static void UpdateBallScale(Puck puck, float scale)
    {
        try
        {
            Transform ballMesh = puck.transform.Find("BallMesh");
            if (ballMesh != null)
            {
                ballMesh.localScale = Vector3.one * (scale * 0.5f); // Apply 0.5 multiplier
                
                // Update collider to match
                SphereCollider sphereCollider = puck.GetComponent<SphereCollider>();
                if (sphereCollider != null)
                {
                    sphereCollider.radius = 0.5f * (scale * 0.5f); // Apply 0.5 multiplier
                }
                
                Debug.Log($"[Balls] Updated puck {puck.GetInstanceID()} to scale {scale}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error updating ball scale: {ex.Message}");
        }
    }
    
    private static void RestorePuckFromBall(Puck puck)
    {
        try
        {
            int puckId = puck.GetInstanceID();
            
            // Find and destroy the ball mesh
            Transform ballMesh = puck.transform.Find("BallMesh");
            if (ballMesh != null)
            {
                UnityEngine.Object.Destroy(ballMesh.gameObject);
                Debug.Log($"[Balls] Removed ball mesh from puck {puckId}");
            }
            
            // Restore original mesh renderers
            MeshRenderer[] renderers = puck.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in renderers)
            {
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }
            
            // Replace sphere collider with box collider
            SphereCollider sphereCollider = puck.GetComponent<SphereCollider>();
            if (sphereCollider != null)
            {
                UnityEngine.Object.Destroy(sphereCollider);
                BoxCollider boxCollider = puck.gameObject.AddComponent<BoxCollider>();
                boxCollider.size = new Vector3(1f, 0.25f, 1f); // Default puck size
                Debug.Log($"[Balls] Restored BoxCollider for puck {puckId}");
            }
            
            // Remove from modified tracking
            Balls.modifiedPucks.Remove(puckId);
            
            Debug.Log($"[Balls] ✅ Restored puck {puckId} from ball");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[Balls] Error restoring puck from ball: {ex.Message}");
        }
    }
}
