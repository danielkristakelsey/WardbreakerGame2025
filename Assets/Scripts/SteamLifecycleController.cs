using UnityEngine;
using UnityEngine.Events;
using Steamworks;

/// <summary>
/// SteamLifecycleController - Advanced Steam API lifecycle management
/// Handles proper initialization, shutdown, and prevents Steam from controlling Unity's lifecycle
/// Provides comprehensive safeguards for Editor and Build environments
/// </summary>
public class SteamLifecycleController : MonoBehaviour
{
    [Header("Lifecycle Settings")]
    [SerializeField] private bool preventSteamControlledQuit = true;
    [SerializeField] private bool autoShutdownOnDestroy = true;
    [SerializeField] private bool enableDetailedLogging = true;
    [SerializeField] private float shutdownTimeoutSeconds = 5.0f;
    
    [Header("Events")]
    public UnityEvent OnSteamInitialized;
    public UnityEvent OnSteamShutdown;
    public UnityEvent OnSteamConnectionLost;
    
    private bool hasRegisteredCallbacks = false;
    private bool isManualShutdown = false;
    private static bool isQuitting = false;
    
    private void Awake()
    {
        isQuitting = false; // Reset on start
        
        // Ensure we're the first to register lifecycle callbacks
        DontDestroyOnLoad(gameObject);
        
        if (preventSteamControlledQuit)
        {
            RegisterLifecycleCallbacks();
        }
        
        if (enableDetailedLogging)
            Debug.Log("[SteamLifecycleController] Steam lifecycle controller initialized");
    }
    
    private void Start()
    {
        // Check initial Steam state
        CheckSteamStatus();
    }
    
    private void RegisterLifecycleCallbacks()
    {
        if (!hasRegisteredCallbacks)
        {
            // Register Unity lifecycle callbacks
            Application.wantsToQuit += OnApplicationWantsToQuit;
            Application.quitting += OnApplicationQuitting;
            
            hasRegisteredCallbacks = true;
            
            if (enableDetailedLogging)
                Debug.Log("[SteamLifecycleController] Lifecycle callbacks registered");
        }
    }
    
    private void UnregisterLifecycleCallbacks()
    {
        if (hasRegisteredCallbacks)
        {
            Application.wantsToQuit -= OnApplicationWantsToQuit;
            Application.quitting -= OnApplicationQuitting;
            
            hasRegisteredCallbacks = false;
            
            if (enableDetailedLogging)
                Debug.Log("[SteamLifecycleController] Lifecycle callbacks unregistered");
        }
    }
    
    private void CheckSteamStatus()
    {
        // CRITICAL FIX: Don't access SteamManager.Initialized during shutdown as it might create new instances
        if (!isQuitting)
        {
            bool wasInitialized = SteamManager.Initialized;
            
            if (wasInitialized && OnSteamInitialized != null)
            {
                OnSteamInitialized.Invoke();
            }
        }
    }
    
    private void Update()
    {
        // CRITICAL FIX: Don't access Steam during application shutdown
        if (!isQuitting)
        {
            // Monitor Steam connection status
            if (SteamManager.Initialized)
            {
                // Periodically check if Steam is still running
                if (!SteamAPI.IsSteamRunning())
                {
                    if (enableDetailedLogging)
                        Debug.LogWarning("[SteamLifecycleController] Steam client appears to have stopped");
                        
                    if (OnSteamConnectionLost != null)
                        OnSteamConnectionLost.Invoke();
                }
            }
        }
    }
    
    private bool OnApplicationWantsToQuit()
    {
        isQuitting = true;
        
        if (enableDetailedLogging)
            Debug.Log("[SteamLifecycleController] Application wants to quit - handling gracefully");
            
        if (preventSteamControlledQuit && Application.isEditor)
        {
            // In Editor, we control the quit process
            // CRITICAL FIX: Check if Steam is initialized without potentially creating new instances
            if (!isManualShutdown && SteamManager.Initialized)
            {
                Debug.Log("[SteamLifecycleController] Performing controlled Steam shutdown before quit");
                // Don't start coroutines during shutdown - call synchronous shutdown instead
                PerformSynchronousShutdown();
                return true; // Allow quit in Editor
            }
        }
        
        return true; // Allow quit to proceed
    }
    
    private void OnApplicationQuitting()
    {
        isQuitting = true;
        
        if (enableDetailedLogging)
            Debug.Log("[SteamLifecycleController] Application is quitting - final cleanup");
            
        PerformFinalCleanup();
    }
    
    private System.Collections.IEnumerator PerformControlledShutdown()
    {
        if (SteamManager.Initialized)
        {
            Debug.Log("[SteamLifecycleController] Starting controlled Steam shutdown...");
            
            // Notify about shutdown
            if (OnSteamShutdown != null)
                OnSteamShutdown.Invoke();
            
            // Perform manual shutdown
            SteamManager.ManualShutdown();
            
            // Wait for shutdown to complete
            float timeout = shutdownTimeoutSeconds;
            while (SteamManager.Initialized && timeout > 0)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            
            if (timeout <= 0 && SteamManager.Initialized)
            {
                Debug.LogWarning("[SteamLifecycleController] Steam shutdown timed out");
            }
            else
            {
                Debug.Log("[SteamLifecycleController] Controlled Steam shutdown completed");
            }
        }
        
        isManualShutdown = true;
    }
    
    private void PerformSynchronousShutdown()
    {
        if (SteamManager.Initialized)
        {
            Debug.Log("[SteamLifecycleController] Performing synchronous Steam shutdown...");
            
            // Notify about shutdown
            if (OnSteamShutdown != null)
                OnSteamShutdown.Invoke();
            
            // Perform manual shutdown
            SteamManager.ManualShutdown();
            
            Debug.Log("[SteamLifecycleController] Synchronous Steam shutdown completed");
        }
        
        isManualShutdown = true;
    }
    
    private void PerformFinalCleanup()
    {
        // Unregister callbacks
        UnregisterLifecycleCallbacks();
        
        // Final Steam cleanup if needed - but don't access SteamManager.Initialized during shutdown
        // as it might create new instances
        if (!isManualShutdown && !isQuitting)
        {
            if (SteamManager.Initialized)
            {
                Debug.Log("[SteamLifecycleController] Final Steam cleanup");
                SteamManager.ManualShutdown();
            }
        }
    }
    
    public void ManualSteamShutdown()
    {
        if (enableDetailedLogging)
            Debug.Log("[SteamLifecycleController] Manual Steam shutdown requested via UI");
            
        StartCoroutine(PerformControlledShutdown());
    }
    
    public void RestartSteamConnection()
    {
        if (enableDetailedLogging)
            Debug.Log("[SteamLifecycleController] Restart Steam connection not implemented - requires scene restart");
            
        // Note: Steam API doesn't support runtime reinitialization
        // This would require reloading the scene or restarting the application
        Debug.LogWarning("[SteamLifecycleController] Steam restart requires application restart");
    }
    
    private void OnDestroy()
    {
        if (enableDetailedLogging)
            Debug.Log("[SteamLifecycleController] Lifecycle controller being destroyed");
            
        if (autoShutdownOnDestroy)
        {
            // CRITICAL FIX: During OnDestroy, we must be very careful not to access SteamManager.Instance
            // as it might create new instances. Only clean up callbacks.
            UnregisterLifecycleCallbacks();
            
            // Only attempt Steam shutdown if we're not in the middle of application quitting
            // and we haven't already done a manual shutdown
            if (!isQuitting && !isManualShutdown)
            {
                // Try to shut down Steam, but be prepared for the SteamManager to potentially be null
                try
                {
                    SteamManager.ManualShutdown();
                }
                catch (System.Exception e)
                {
                    if (enableDetailedLogging)
                        Debug.LogWarning($"[SteamLifecycleController] Could not shutdown Steam during destroy: {e.Message}");
                }
            }
        }
        else
        {
            // Still need to unregister callbacks even if autoShutdownOnDestroy is false
            UnregisterLifecycleCallbacks();
        }
    }
    
    // Public methods for UI integration
    public bool IsSteamRunning => !isQuitting && SteamManager.Initialized && SteamAPI.IsSteamRunning();
    public bool IsShutdownInProgress => isManualShutdown;
    
    /// <summary>
    /// Get detailed Steam lifecycle status for debugging
    /// </summary>
    public string GetLifecycleStatus()
    {
        string status = "Steam Lifecycle Status:\n";
        
        // CRITICAL FIX: Don't access SteamManager.Initialized during shutdown
        if (!isQuitting)
        {
            bool steamInitialized = SteamManager.Initialized;
            status += $"Steam Initialized: {steamInitialized}\n";
            status += $"Steam Running: {(steamInitialized ? SteamAPI.IsSteamRunning().ToString() : "N/A")}\n";
        }
        else
        {
            status += "Steam Initialized: N/A (Application Quitting)\n";
            status += "Steam Running: N/A (Application Quitting)\n";
        }
        
        status += $"Callbacks Registered: {hasRegisteredCallbacks}\n";
        status += $"Manual Shutdown: {isManualShutdown}\n";
        status += $"Prevent Controlled Quit: {preventSteamControlledQuit}\n";
        status += $"Application Is Editor: {Application.isEditor}\n";
        status += $"Application Is Quitting: {isQuitting}";
        
        return status;
    }
}