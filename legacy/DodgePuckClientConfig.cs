using System;
using System.ComponentModel;

/// <summary>
/// DodgePuck client-side configuration
/// </summary>
[Serializable]
public class DodgePuckClientConfig
{
    [Description("Enable debug logging on client")]
    public bool Debug { get; set; } = false;

    [Description("Show DodgePuck UI elements (kill feed, status)")]
    public bool ShowUI { get; set; } = true;
    
    [Description("Enable dodgeball hit sound effects")]
    public bool EnableHitSounds { get; set; } = true;
    
    [Description("Use default game puck sounds instead of custom sounds")]
    public bool UseDefaultSounds { get; set; } = false;
    
    [Description("Hit sound volume (0.0 - 1.0)")]
    public float HitSoundVolume { get; set; } = 1.0f;
    
    [Description("Show kill feed notifications")]
    public bool ShowKillFeed { get; set; } = true;
    
    [Description("Show revival queue position")]
    public bool ShowRevivalQueue { get; set; } = true;
    
    [Description("Auto-load ice skin mode: 0=Default, 1=Light, 2=Dark")]
    public int IceSkinMode { get; set; } = 0;
}
