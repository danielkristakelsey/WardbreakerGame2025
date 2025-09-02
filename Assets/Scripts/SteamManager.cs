using UnityEngine;
using Steamworks;

/// <summary>
/// SteamManager - Singleton manager for handling Steam API initialization and callbacks.
/// This script handles Steam API initialization, graceful error handling when Steam is not running,
/// and provides singleton access throughout the application.
/// </summary>
public class SteamManager : MonoBehaviour
{
    private static SteamManager s_instance;
    private static bool s_EverInitialized = false;

    private bool m_bInitialized = false;
    private SteamAPIWarningMessageHook_t m_SteamAPIWarningMessageHook;
    
    // Shutdown control flags
    private static bool s_isShuttingDown = false;
    private static bool s_applicationIsQuitting = false;
    private bool m_hasBeenDestroyed = false;

    /// <summary>
    /// Returns the singleton instance of SteamManager
    /// </summary>
    public static SteamManager Instance
    {
        get
        {
            // CRITICAL FIX: Prevent creation during application shutdown or when we're already shutting down
            if (s_instance == null && !s_isShuttingDown && !s_applicationIsQuitting)
            {
                return new GameObject("SteamManager").AddComponent<SteamManager>();
            }
            return s_instance;
        }
    }

    /// <summary>
    /// Returns true if Steam API has been successfully initialized
    /// </summary>
    public static bool Initialized
    {
        get
        {
            // CRITICAL FIX: Prevent accessing Instance during shutdown which would create new SteamManager
            if (s_isShuttingDown || s_applicationIsQuitting || s_instance == null)
            {
                return false;
            }
            return s_instance.m_bInitialized;
        }
    }

    private static void SteamAPIDebugTextHook(int nSeverity, System.Text.StringBuilder pchDebugText)
    {
        Debug.LogWarning("[Steamworks.NET] " + pchDebugText);
    }

    [AOT.MonoPInvokeCallback(typeof(SteamAPIWarningMessageHook_t))]
    private static void SteamAPIWarningMessageHook(int nSeverity, System.Text.StringBuilder pchDebugText)
    {
        Debug.LogWarning("[Steamworks.NET] " + pchDebugText);
    }

    private void Awake()
    {
        // Only one instance of SteamManager at a time!
        if (s_instance != null)
        {
            Destroy(gameObject);
            return;
        }
        s_instance = this;

        if (s_EverInitialized)
        {
            // This is almost always an error.
            // The most common case where this happens is when SteamManager gets destroyed because of Application.Quit(),
            // and then some Steamworks code in some other OnDestroy gets called afterwards, creating a new SteamManager.
            // You should never call Steamworks functions in OnDestroy, always prefer OnApplicationFocus(false).
            Debug.LogError("[Steamworks.NET] CRITICAL: Tried to Initialize the SteamAPI twice in one session! " + 
                          "This usually means another script is accessing SteamManager.Instance during shutdown. " +
                          "Check your OnDestroy methods and remove any Steamworks calls from them.");
            
            // Instead of throwing an exception, destroy this duplicate instance and return
            Destroy(gameObject);
            return;
        }

        // Make sure the game doesn't close when the window loses focus in Editor
        if (Application.isEditor)
        {
            Application.runInBackground = true;
        }
        
        // Register application lifecycle handlers
        Application.wantsToQuit += OnWantsToQuit;
        Application.quitting += OnApplicationQuitting;

        // We want our SteamManager Instance to persist across scenes.
        DontDestroyOnLoad(gameObject);

        if (!Packsize.Test())
        {
            Debug.LogError("[Steamworks.NET] Packsize Test returned false, the wrong version of Steamworks.NET is being run in this platform.", this);
        }

        if (!DllCheck.Test())
        {
            Debug.LogError("[Steamworks.NET] DllCheck Test returned false, One or more of the Steamworks binaries seems to be the wrong version.", this);
        }

        try
        {
            // If Steam is not running or the game wasn't started through Steam, SteamAPI_Init() will fail.
            if (SteamAPI.Init())
            {
                m_bInitialized = true;
                Debug.Log("[Steamworks.NET] Steam API initialized successfully!");
                Debug.Log("[Steamworks.NET] App ID: " + SteamUtils.GetAppID().ToString());
                Debug.Log("[Steamworks.NET] Steam User: " + SteamFriends.GetPersonaName());
                Debug.Log("[Steamworks.NET] Steam Level: " + SteamUser.GetPlayerSteamLevel());
            }
            else
            {
                Debug.LogError("[Steamworks.NET] Steam API failed to initialize. Make sure Steam is running and the game was launched through Steam!");
            }
        }
        catch (System.DllNotFoundException e)
        {
            Debug.LogError("[Steamworks.NET] Could not load [lib]steam_api.dll/so/dylib. It's likely not in the correct location. Refer to the README for more details.\n" + e, this);

            Application.Quit();
        }

        if (m_bInitialized)
        {
            s_EverInitialized = true;

            if (m_SteamAPIWarningMessageHook == null)
            {
                // Set up our callback to receive warning messages from Steam.
                // You must launch with "-debug_steamapi" in the launch args to receive warnings.
                m_SteamAPIWarningMessageHook = SteamAPIWarningMessageHook;
                SteamUtils.SetWarningMessageHook(m_SteamAPIWarningMessageHook);
            }
        }
    }

    private void OnEnable()
    {
        if (s_instance == null)
        {
            s_instance = this;
        }
    }

    private void OnDestroy()
    {
        if (s_instance != this)
        {
            return;
        }
        
        m_hasBeenDestroyed = true;
        
        // Unregister callbacks first to prevent any further calls
        Application.wantsToQuit -= OnWantsToQuit;
        Application.quitting -= OnApplicationQuitting;
        
        // Only shutdown if we haven't already started shutdown process
        if (!s_isShuttingDown && !s_applicationIsQuitting)
        {
            ShutdownSteamAPI();
        }
        
        // Clear instance reference AFTER shutdown to prevent recreation
        s_instance = null;
    }

    private void OnApplicationQuit()
    {
        Debug.Log("[Steamworks.NET] OnApplicationQuit called");
        if (!s_isShuttingDown)
        {
            ShutdownSteamAPI();
        }
    }
    
    private void OnApplicationQuitting()
    {
        Debug.Log("[Steamworks.NET] OnApplicationQuitting called");
        s_applicationIsQuitting = true;
        if (!s_isShuttingDown)
        {
            ShutdownSteamAPI();
        }
    }
    
    // Prevent Steam from force-closing Unity in Editor
    private bool OnWantsToQuit()
    {
        Debug.Log("[Steamworks.NET] Application wants to quit");
        s_applicationIsQuitting = true;
        
        if (Application.isEditor)
        {
            Debug.Log("[Steamworks.NET] Application wants to quit - intercepted in Editor mode");
            // In editor, we allow Unity to handle quit requests normally
            // Steam should not force-close the Unity Editor
            if (m_bInitialized && !s_isShuttingDown)
            {
                ShutdownSteamAPI();
            }
            return true; // Allow quit in Editor
        }
        
        // In builds, handle normally
        if (m_bInitialized && !s_isShuttingDown)
        {
            ShutdownSteamAPI();
        }
        return true;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!m_bInitialized || s_isShuttingDown || s_applicationIsQuitting)
        {
            return;
        }

        if (!hasFocus)
        {
            Debug.Log("[Steamworks.NET] Application lost focus");
            // Run callbacks to ensure Steam knows our current state
            SteamAPI.RunCallbacks();
        }
        else
        {
            Debug.Log("[Steamworks.NET] Application gained focus - running callbacks");
            SteamAPI.RunCallbacks();
        }
    }

    /// <summary>
    /// Properly shutdown the Steam API with game status clearing
    /// </summary>
    private void ShutdownSteamAPI()
    {
        if (!m_bInitialized || s_isShuttingDown)
        {
            return;
        }
        
        s_isShuttingDown = true;
        Debug.Log("[Steamworks.NET] Starting proper Steam API shutdown sequence...");
        
        try
        {
            // Step 1: Clear the "playing" status explicitly
            if (SteamAPI.IsSteamRunning())
            {
                Debug.Log("[Steamworks.NET] Clearing game playing status...");
                
                // ENHANCED: More thorough status clearing
                // Clear any Steam Rich Presence that might keep the game "active"
                SteamFriends.ClearRichPresence();
                
                // Run callbacks multiple times to ensure Steam gets the message
                for (int i = 0; i < 3; i++)
                {
                    SteamAPI.RunCallbacks();
                    System.Threading.Thread.Sleep(50);
                }
                
                Debug.Log("[Steamworks.NET] Rich presence cleared and callbacks processed");
            }
            
            // Step 2: Additional cleanup before shutdown
            Debug.Log("[Steamworks.NET] Performing final cleanup before Steam shutdown...");
            
            // Ensure any pending Steam operations are completed
            if (SteamAPI.IsSteamRunning())
            {
                // Final callback processing
                SteamAPI.RunCallbacks();
                System.Threading.Thread.Sleep(100);
            }
            
            // Step 3: Shutdown the Steam API
            Debug.Log("[Steamworks.NET] Shutting down Steam API...");
            SteamAPI.Shutdown();
            
            // Step 4: Clear our state
            m_bInitialized = false;
            
            // Step 5: Final delay to ensure Steam processes the shutdown completely
            System.Threading.Thread.Sleep(100);
            
            Debug.Log("[Steamworks.NET] Steam API shutdown complete - game status should be fully cleared");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Steamworks.NET] Error during Steam API shutdown: {e.Message}");
            m_bInitialized = false;
        }
        finally
        {
            // Note: Don't reset s_isShuttingDown here during app quit - it prevents recreation
            if (!s_applicationIsQuitting)
            {
                s_isShuttingDown = false;
            }
        }
    }

    private void Update()
    {
        if (!m_bInitialized || s_isShuttingDown || s_applicationIsQuitting)
        {
            return;
        }

        // Run Steam client callbacks
        SteamAPI.RunCallbacks();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (!m_bInitialized || s_isShuttingDown || s_applicationIsQuitting)
        {
            return;
        }

        if (pauseStatus)
        {
            Debug.Log("[Steamworks.NET] Application paused - running final callbacks");
            // Ensure Steam knows we're pausing
            SteamAPI.RunCallbacks();
        }
        else
        {
            Debug.Log("[Steamworks.NET] Application resumed");
        }
    }

    /// <summary>
    /// Test method to verify Steam overlay functionality
    /// </summary>
    public void TestSteamOverlay()
    {
        if (!m_bInitialized)
        {
            Debug.LogWarning("[Steamworks.NET] Steam not initialized - cannot test overlay");
            return;
        }

        if (SteamUtils.IsOverlayEnabled())
        {
            Debug.Log("[Steamworks.NET] Steam overlay is enabled - opening store page");
            SteamFriends.ActivateGameOverlayToStore(new AppId_t(480), EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
        }
        else
        {
            Debug.LogWarning("[Steamworks.NET] Steam overlay is disabled!");
        }
    }

    /// <summary>
    /// Get Steam user information
    /// </summary>
    /// <returns>String containing basic Steam user info</returns>
    public string GetSteamUserInfo()
    {
        if (!m_bInitialized)
        {
            return "Steam not initialized";
        }

        string info = $"Steam User: {SteamFriends.GetPersonaName()}\n";
        info += $"Steam Level: {SteamUser.GetPlayerSteamLevel()}\n";
        info += $"App ID: {SteamUtils.GetAppID()}\n";
        info += $"Overlay Enabled: {SteamUtils.IsOverlayEnabled()}";
        
        return info;
    }
    
    /// <summary>
    /// Manually shutdown Steam API (for testing or controlled shutdown)
    /// </summary>
    public static void ManualShutdown()
    {
        if (s_instance != null && s_instance.m_bInitialized)
        {
            Debug.Log("[Steamworks.NET] Manual shutdown requested");
            s_instance.ShutdownSteamAPI();
        }
        else
        {
            Debug.Log("[Steamworks.NET] Manual shutdown requested but Steam not initialized");
        }
    }
    
    /// <summary>
    /// Check if Steam is properly shut down
    /// </summary>
    public static bool IsShutDown => !s_EverInitialized || (s_instance != null && !s_instance.m_bInitialized);
    
    /// <summary>
    /// Force clear Steam Rich Presence and run callbacks to ensure clean status
    /// </summary>
    public static void ForceClearSteamStatus()
    {
        if (s_instance != null && s_instance.m_bInitialized && !s_isShuttingDown)
        {
            Debug.Log("[Steamworks.NET] Force clearing Steam status and rich presence...");
            
            try
            {
                // Clear Rich Presence
                SteamFriends.ClearRichPresence();
                
                // Run callbacks multiple times
                for (int i = 0; i < 5; i++)
                {
                    SteamAPI.RunCallbacks();
                    System.Threading.Thread.Sleep(20);
                }
                
                Debug.Log("[Steamworks.NET] Steam status force-cleared");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[Steamworks.NET] Error force-clearing Steam status: {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("[Steamworks.NET] Cannot force clear Steam status - Steam not initialized or shutting down");
        }
    }
    
    /// <summary>
    /// DANGEROUS: Reset all static state - only for testing/debugging purposes
    /// This should NEVER be called during normal gameplay
    /// </summary>
    public static void ResetStaticState()
    {
        Debug.LogWarning("[Steamworks.NET] DANGER: Resetting all static state - this should only be used for testing!");
        s_EverInitialized = false;
        s_isShuttingDown = false;
        s_applicationIsQuitting = false;
        s_instance = null;
    }
}