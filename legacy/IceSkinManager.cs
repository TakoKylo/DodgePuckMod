using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;
using HarmonyLib;

/// <summary>
/// Manages ice skin forcing for dodgeball court
/// Directly loads and applies ice textures from the workshop pack
/// </summary>
public class IceSkinManager : MonoBehaviour
{
    private static IceSkinManager instance;
    private Harmony harmony;
    
    // Workshop pack path
    private const string WORKSHOP_PATH = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\2994020\3618415500";
    
    // Current mode
    public enum IceMode
    {
        Default,
        Light,
        Dark
    }
    
    private static IceMode currentMode = IceMode.Default;

    private static Texture2D defaultTexture;
    private static Texture2D lightTexture;
    private static Texture2D darkTexture;
    private static bool texturesLoaded = false;
    
    public static IceSkinManager Instance => instance;
    
    public void Enable()
    {
        try
        {
            instance = this;
            
            // Apply Harmony patches for chat commands
            harmony = new Harmony("dodgeball.iceskin");
            harmony.PatchAll(typeof(PatchIceSkinCommands));
            
            // Load config and set initial mode
            var config = DodgePuckConfigManager.LoadClientConfig();
            if (config != null)
            {
                currentMode = (IceMode)Mathf.Clamp(config.IceSkinMode, 0, 2);
                Debug.Log($"[IceSkinManager] Loaded ice skin mode from config: {currentMode}");
            }
            
            Debug.Log("[IceSkinManager] Enabled - loading ice textures from workshop pack");
            
            // Subscribe to scene change events to reapply skin when arena loads
            try
            {
                var eventManager = MonoBehaviourSingleton<EventManager>.Instance;
                if (eventManager != null)
                {
                    eventManager.AddEventListener("Event_OnGamePhaseChanged", new Action<Dictionary<string, object>>(OnGamePhaseChanged));
                    Debug.Log("[IceSkinManager] Subscribed to game phase events for skin reapplication");
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[IceSkinManager] Could not subscribe to events yet: {ex.Message}");
            }
            
            // Load the ice textures
            StartCoroutine(LoadIceTextures());
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IceSkinManager] Enable error: {ex}");
        }
    }
    
    public void Disable()
    {
        try
        {
            // Unsubscribe from events
            try
            {
                var eventManager = MonoBehaviourSingleton<EventManager>.Instance;
                if (eventManager != null)
                {
                    eventManager.RemoveEventListener("Event_OnGamePhaseChanged", new Action<Dictionary<string, object>>(OnGamePhaseChanged));
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[IceSkinManager] Error unsubscribing from events: {ex.Message}");
            }
            
            harmony?.UnpatchSelf();
            Debug.Log("[IceSkinManager] Disabled");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IceSkinManager] Disable error: {ex}");
        }
    }
    
    private IEnumerator LoadIceTextures()
    {
        // Look for PNG files in the workshop directory
        string defaultPath = Path.Combine(WORKSHOP_PATH, "DodgeBallCourt2.png");
        string lightPath = Path.Combine(WORKSHOP_PATH, "DodgeBallCourt2Clean.png");
        string darkPath = Path.Combine(WORKSHOP_PATH, "DodgeBallCourt2Dark.png");
        
        // Check if files exist
        if (!File.Exists(defaultPath))
        {
            Debug.LogWarning($"[IceSkinManager] Default texture not found: {defaultPath}");
            Debug.Log($"[IceSkinManager] Looking for available PNG files in {WORKSHOP_PATH}");
            if (Directory.Exists(WORKSHOP_PATH))
            {
                var pngFiles = Directory.GetFiles(WORKSHOP_PATH, "*.png");
                foreach (var file in pngFiles)
                {
                    Debug.Log($"[IceSkinManager] Found PNG: {Path.GetFileName(file)}");
                }
            }
        }

        if (!File.Exists(lightPath))
        {
            Debug.LogWarning($"[IceSkinManager] Light texture not found: {lightPath}");
        }
        
        if (!File.Exists(darkPath))
        {
            Debug.LogWarning($"[IceSkinManager] Dark texture not found: {darkPath}");
        }
        
        // Load default texture
        if (File.Exists(defaultPath))
        {
            yield return LoadTexture(defaultPath, tex => {
                defaultTexture = tex;
                Debug.Log("[IceSkinManager] Loaded default ice texture");
            });
        }

        // Load light texture
        if (File.Exists(lightPath))
        {
            yield return LoadTexture(lightPath, tex => {
                lightTexture = tex;
                Debug.Log("[IceSkinManager] Loaded light ice texture");
            });
        }
        
        // Load dark texture
        if (File.Exists(darkPath))
        {
            yield return LoadTexture(darkPath, tex => {
                darkTexture = tex;
                Debug.Log("[IceSkinManager] Loaded dark ice texture");
            });
        }
        
        texturesLoaded = true;
        
        Debug.Log("[IceSkinManager] Textures loaded, will apply DEFAULT mode skin");
        
        // Apply default skin immediately and then with multiple retries
        // Sometimes the ice objects load later in the scene initialization
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(0.5f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(1f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(2f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(3f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(5f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(8f);
        ApplyCurrentSkin();
    }
    
    /// <summary>
    /// Called when game phase changes - reapply skin when joining arena
    /// </summary>
    private void OnGamePhaseChanged(Dictionary<string, object> message)
    {
        try
        {
            if (!texturesLoaded) return;
            
            // Call ToasterReskinLoader's reload methods to refresh ice skins
            ReloadToasterReskinLoader();
            
            // Also apply our skin with multiple retries when phase changes (especially when joining server/arena)
            StartCoroutine(ApplySkinWithDelay());
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IceSkinManager] Error in OnGamePhaseChanged: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Reload ToasterReskinLoader's ice textures by calling its static reload methods
    /// This refreshes ice skins without causing UI duplication
    /// </summary>
    private void ReloadToasterReskinLoader()
    {
        try
        {
            // Use reflection to call ToasterReskinLoader.ReskinRegistry.ReloadPacks()
            var reskinRegistryType = System.Type.GetType("ToasterReskinLoader.ReskinRegistry, ToasterReskinLoader");
            if (reskinRegistryType != null)
            {
                var reloadPacksMethod = reskinRegistryType.GetMethod("ReloadPacks", 
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                
                if (reloadPacksMethod != null)
                {
                    reloadPacksMethod.Invoke(null, null);
                    Debug.Log("[IceSkinManager] Called ReskinRegistry.ReloadPacks()");
                }
            }
            
            // Also call IceSwapper.SetIceTexture() to reapply ice texture
            var iceSwapperType = System.Type.GetType("ToasterReskinLoader.swappers.IceSwapper, ToasterReskinLoader");
            if (iceSwapperType != null)
            {
                var setIceTextureMethod = iceSwapperType.GetMethod("SetIceTexture",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                
                if (setIceTextureMethod != null)
                {
                    setIceTextureMethod.Invoke(null, null);
                    Debug.Log("[IceSkinManager] Called IceSwapper.SetIceTexture()");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[IceSkinManager] Error reloading ToasterReskinLoader: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Apply skin with multiple retries after phase change
    /// More aggressive timing to ensure it applies on first join
    /// </summary>
    private IEnumerator ApplySkinWithDelay()
    {
        // Apply immediately
        ApplyCurrentSkin();
        
        // Then retry with increasing delays
        yield return new WaitForSeconds(0.5f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(1f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(2f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(3f);
        ApplyCurrentSkin();
        
        yield return new WaitForSeconds(5f);
        ApplyCurrentSkin();
    }
    
    private IEnumerator LoadTexture(string path, Action<Texture2D> callback)
    {
        Debug.Log($"[IceSkinManager] Loading texture from: {path}");
        
        if (!File.Exists(path))
        {
            Debug.LogError($"[IceSkinManager] File does not exist: {path}");
            yield break;
        }
        
        // Use UnityWebRequest to load the texture
        string uri = "file:///" + path.Replace("\\", "/");
        Debug.Log($"[IceSkinManager] Using URI: {uri}");
        
        using (UnityEngine.Networking.UnityWebRequest www = UnityEngine.Networking.UnityWebRequestTexture.GetTexture(uri))
        {
            yield return www.SendWebRequest();
            
            if (www.result != UnityEngine.Networking.UnityWebRequest.Result.Success)
            {
                Debug.LogError($"[IceSkinManager] Failed to load texture: {www.error}");
                yield break;
            }
            
            Texture2D texture = UnityEngine.Networking.DownloadHandlerTexture.GetContent(www);
            if (texture != null)
            {
                Debug.Log($"[IceSkinManager] Texture loaded successfully: {texture.width}x{texture.height}");
                callback?.Invoke(texture);
            }
            else
            {
                Debug.LogError($"[IceSkinManager] Texture is null after download");
            }
        }
    }
    
    /// <summary>
    /// Apply the current ice skin based on dark mode setting
    /// </summary>
    public static void ApplyCurrentSkin()
    {
        try
        {
            if (!texturesLoaded)
            {
                Debug.LogWarning("[IceSkinManager] Textures not loaded yet");
                return;
            }
            
            Texture2D targetTexture = null;
            string modeName = "";
            
            switch (currentMode)
            {
                case IceMode.Default:
                    targetTexture = defaultTexture;
                    modeName = "Default";
                    break;
                case IceMode.Light:
                    targetTexture = lightTexture;
                    modeName = "Light";
                    break;
                case IceMode.Dark:
                    targetTexture = darkTexture;
                    modeName = "Dark";
                    break;
            }
            
            if (targetTexture == null)
            {
                Debug.LogWarning($"[IceSkinManager] {modeName} texture is null");
                return;
            }
            
            // Find all ice renderers
            int appliedCount = 0;
            var allRenderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            
            Debug.Log($"[IceSkinManager] Searching {allRenderers.Length} renderers for ice surfaces...");
            
            foreach (var renderer in allRenderers)
            {
                if (renderer == null || renderer.gameObject == null) continue;
                
                // Check if this is an ice surface
                if (renderer.gameObject.layer == LayerMask.NameToLayer("Ice") ||
                    renderer.gameObject.name.Contains("Ice") ||
                    renderer.gameObject.name.Contains("ice") ||
                    renderer.gameObject.name.Contains("Rink"))
                {
                    if (renderer.material != null)
                    {
                        renderer.material.mainTexture = targetTexture;
                        appliedCount++;
                        Debug.Log($"[IceSkinManager] Applied to: {renderer.gameObject.name} (layer: {LayerMask.LayerToName(renderer.gameObject.layer)})");
                    }
                }
            }
            
            Debug.Log($"[IceSkinManager] Applied {modeName.ToUpper()} ice texture to {appliedCount} objects");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IceSkinManager] Error applying skin: {ex}");
        }
    }
    

    /// Set the ice skin mode
    public static void SetMode(IceMode mode, bool forceApply = false)
    {
        if (currentMode != mode || forceApply)
        {
            currentMode = mode;
            Debug.Log($"[IceSkinManager] Switched to {mode.ToString().ToUpper()} mode");
            ApplyCurrentSkin();
        }
    }
}

/// Chat command patch to handle /defaultmode, /lightmode, and /darkmode commands

[HarmonyPatch(typeof(UIChat), "Client_SendClientChatMessage")]
public static class PatchIceSkinCommands
{
    [HarmonyPrefix]
    public static bool Prefix(string message)
    {
        try
        {
            string msg = message.Trim().ToLower();

            // Handle /defaultmode command
            if (msg == "/defaultmode" || msg == "/default")
            {
                IceSkinManager.SetMode(IceSkinManager.IceMode.Default);
                return false; // Suppress chat message
            }
            
            // Handle /lightmode command
            if (msg == "/lightmode" || msg == "/light")
            {
                IceSkinManager.SetMode(IceSkinManager.IceMode.Light);
                return false; // Suppress chat message
            }
            
            // Handle /darkmode command
            if (msg == "/darkmode" || msg == "/dark")
            {
                IceSkinManager.SetMode(IceSkinManager.IceMode.Dark);
                return false; // Suppress chat message
            }
            
            return true; // Allow other messages
        }
        catch (Exception ex)
        {
            Debug.LogError($"[IceSkinManager] Error in chat command patch: {ex.Message}");
            return true;
        }
    }
}
