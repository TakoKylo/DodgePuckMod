using System;
using UnityEngine;

/// <summary>
/// Monitors goal events and notifies the DodgePuckMod when a puck enters
/// This component should be attached to Goal objects in the scene
/// </summary>
public class DodgePuckGoalMonitor : MonoBehaviour
{
    private Goal goal;
    private DodgePuckMod dodgePuckMod;
    
    private void Start()
    {
        goal = GetComponent<Goal>();
        if (goal == null)
        {
            Debug.LogError("[DodgePuckGoalMonitor] No Goal component found!");
            return;
        }
        
        // Find the DodgePuckMod instance
        dodgePuckMod = UnityEngine.Object.FindFirstObjectByType<DodgePuckMod>();
        if (dodgePuckMod == null)
        {
            Debug.LogWarning("[DodgePuckGoalMonitor] DodgePuckMod not found in scene");
        }
        
        // Listen for puck entering goal
        MonoBehaviourSingleton<EventManager>.Instance.AddEventListener(
            "Event_OnPuckEnterGoal", 
            new Action<System.Collections.Generic.Dictionary<string, object>>(OnPuckEnterGoal)
        );
    }
    
    private void OnDestroy()
    {
        MonoBehaviourSingleton<EventManager>.Instance?.RemoveEventListener(
            "Event_OnPuckEnterGoal", 
            new Action<System.Collections.Generic.Dictionary<string, object>>(OnPuckEnterGoal)
        );
    }
    
    private void OnPuckEnterGoal(System.Collections.Generic.Dictionary<string, object> message)
    {
        try
        {
            if (dodgePuckMod == null || goal == null) return;
            
            Goal eventGoal = message["goal"] as Goal;
            Puck puck = message["puck"] as Puck;
            
            // Check if this is our goal
            if (eventGoal == goal && puck != null)
            {
                dodgePuckMod.OnPuckEnterGoal(goal, puck);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"[DodgePuckGoalMonitor] Error in OnPuckEnterGoal: {ex.Message}");
        }
    }
}
