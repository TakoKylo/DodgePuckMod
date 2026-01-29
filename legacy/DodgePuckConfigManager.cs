using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Manages DodgePuck configuration files
/// </summary>
public static class DodgePuckConfigManager
{
    private const string CLIENT_CONFIG_FILENAME = "dodgepuck_client_config.json";
    
    // Cached config to avoid repeated file reads
    private static DodgePuckClientConfig _cachedClientConfig;
    private static bool _configLoaded = false;

    /// <summary>
    /// Check if running on dedicated server - client configs should not be created on servers
    /// </summary>
    private static bool IsDedicatedServer()
    {
        return Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
    }

    public static string GetClientConfigPath()
    {
        // Don't create ModHub folder on dedicated servers
        if (IsDedicatedServer())
        {
            return null;
        }
        
        string root = Application.dataPath;
        
        if (root.EndsWith("Puck_Data"))
        {
            root = Directory.GetParent(root).FullName;
        }
        
        // Use config/ModHub folder
        string configFolder = Path.Combine(root, "config");
        string modHubFolder = Path.Combine(configFolder, "ModHub");
        
        // Migrate from old location (config/dodgepuck_client_config.json) if needed
        string legacyPath = Path.Combine(configFolder, CLIENT_CONFIG_FILENAME);
        string newPath = Path.Combine(modHubFolder, CLIENT_CONFIG_FILENAME);
        
        if (File.Exists(legacyPath) && !File.Exists(newPath))
        {
            try
            {
                Directory.CreateDirectory(modHubFolder);
                File.Move(legacyPath, newPath);
                Debug.Log($"[DodgePuck] Migrated client config from {legacyPath} to {newPath}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[DodgePuck] Failed to migrate config: {ex.Message}");
            }
        }
        
        if (!Directory.Exists(modHubFolder))
        {
            Directory.CreateDirectory(modHubFolder);
        }
        
        return newPath;
    }

    /// <summary>
    /// Get the cached client config, loading from disk only once
    /// </summary>
    public static DodgePuckClientConfig LoadClientConfig()
    {
        if (_configLoaded && _cachedClientConfig != null)
        {
            return _cachedClientConfig;
        }
        
        string path = GetClientConfigPath();
        
        try
        {
            if (File.Exists(path))
            {
                string json = File.ReadAllText(path);
                _cachedClientConfig = JsonConvert.DeserializeObject<DodgePuckClientConfig>(json);
                _configLoaded = true;
                Debug.Log($"[DodgePuck] Loaded client config from: {path}");
                return _cachedClientConfig;
            }
            else
            {
                Debug.Log($"[DodgePuck] Client config not found at {path}, creating default...");
                _cachedClientConfig = new DodgePuckClientConfig();
                _configLoaded = true;
                SaveClientConfig(_cachedClientConfig);
                return _cachedClientConfig;
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuck] Error loading client config: {ex.Message}");
            return new DodgePuckClientConfig();
        }
    }

    public static void SaveClientConfig(DodgePuckClientConfig config)
    {
        string path = GetClientConfigPath();
        
        try
        {
            string json = JsonConvert.SerializeObject(config, Formatting.Indented);
            File.WriteAllText(path, json);
            // Update cached config when saving
            _cachedClientConfig = config;
            _configLoaded = true;
            Debug.Log($"[DodgePuck] Saved client config to: {path}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuck] Error saving client config: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Force reload config from disk (call after settings UI changes)
    /// </summary>
    public static void ReloadConfig()
    {
        _configLoaded = false;
        _cachedClientConfig = null;
        LoadClientConfig();
    }
}
