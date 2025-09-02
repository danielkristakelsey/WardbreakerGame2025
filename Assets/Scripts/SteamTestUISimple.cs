using UnityEngine;
using UnityEngine.UI;
using Steamworks;

/// <summary>
/// Simple, reliable Steam testing UI using Unity's built-in OnGUI system
/// This provides a fallback UI that will always work, even if Canvas-based UI fails
/// Automatically displays Steam connection status and provides basic testing functionality
/// </summary>
public class SteamTestUISimple : MonoBehaviour
{
    [Header("Simple UI Settings")]
    [SerializeField] private bool showSimpleGUI = true;
    [SerializeField] private bool autoRefresh = true;
    [SerializeField] private float refreshInterval = 1.0f;
    
    private float lastRefreshTime;
    private bool steamConnected;
    private string steamUserInfo = "";
    private string connectionStatus = "Checking...";
    
    private void Start()
    {
        Debug.Log("[SteamTestUISimple] Simple Steam UI initialized");
        RefreshSteamInfo();
    }
    
    private void Update()
    {
        if (autoRefresh && Time.time - lastRefreshTime > refreshInterval)
        {
            RefreshSteamInfo();
            lastRefreshTime = Time.time;
        }
    }
    
    private void RefreshSteamInfo()
    {
        steamConnected = SteamManager.Initialized;
        
        if (steamConnected)
        {
            connectionStatus = "CONNECTED";
            try
            {
                steamUserInfo = $"User: {SteamFriends.GetPersonaName()}\n" +
                              $"Level: {SteamUser.GetPlayerSteamLevel()}\n" +
                              $"App ID: {SteamUtils.GetAppID()}\n" +
                              $"Steam ID: {SteamUser.GetSteamID()}\n" +
                              $"Overlay: {(SteamUtils.IsOverlayEnabled() ? "Enabled" : "Disabled")}\n" +
                              $"Running: {(SteamAPI.IsSteamRunning() ? "Yes" : "No")}";
            }
            catch (System.Exception e)
            {
                steamUserInfo = $"Error getting user info: {e.Message}";
                Debug.LogError($"[SteamTestUISimple] Error: {e.Message}");
            }
        }
        else
        {
            connectionStatus = "DISCONNECTED";
            steamUserInfo = "Steam not connected.\n\nTo fix:\n1. Make sure Steam is running\n2. Restart Unity\n3. Launch through Steam for testing";
        }
    }
    
    private void OnGUI()
    {
        if (!showSimpleGUI) return;
        
        // Set up GUI style
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 18;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.normal.textColor = Color.white;
        
        GUIStyle statusStyle = new GUIStyle(GUI.skin.label);
        statusStyle.fontSize = 14;
        statusStyle.normal.textColor = steamConnected ? Color.green : Color.red;
        
        GUIStyle infoStyle = new GUIStyle(GUI.skin.label);
        infoStyle.fontSize = 12;
        infoStyle.normal.textColor = Color.white;
        
        GUIStyle buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 12;
        
        // Main UI area
        GUILayout.BeginArea(new Rect(20, 20, 600, 500));
        GUILayout.BeginVertical();
        
        // Title
        GUILayout.Label("STEAM INTEGRATION TEST", titleStyle);
        GUILayout.Space(10);
        
        // Connection status
        GUILayout.Label($"Steam Status: {connectionStatus}", statusStyle);
        GUILayout.Space(10);
        
        // User information
        if (steamConnected)
        {
            GUILayout.Label("Steam User Information:", infoStyle);
            GUILayout.Label(steamUserInfo, infoStyle);
            GUILayout.Space(15);
            
            // Test buttons
            GUILayout.BeginHorizontal();
            
            if (GUILayout.Button("Test Steam Overlay", buttonStyle, GUILayout.Width(150)))
            {
                TestSteamOverlay();
            }
            
            GUILayout.Space(10);
            
            if (GUILayout.Button("Refresh Info", buttonStyle, GUILayout.Width(120)))
            {
                RefreshSteamInfo();
            }
            
            GUILayout.Space(10);
            
            if (GUILayout.Button("Shutdown Steam API", buttonStyle, GUILayout.Width(150)))
            {
                ShutdownSteam();
            }
            
            GUILayout.EndHorizontal();
            GUILayout.Space(15);
        }
        else
        {
            GUILayout.Label(steamUserInfo, infoStyle);
            GUILayout.Space(15);
            
            if (GUILayout.Button("Retry Connection", buttonStyle, GUILayout.Width(150)))
            {
                RefreshSteamInfo();
            }
            GUILayout.Space(15);
        }
        
        // Instructions
        GUILayout.Label("Instructions:", infoStyle);
        string instructions = "1. Make sure Steam is running on your computer\n" +
                            "2. Check the connection status above\n" +
                            "3. If connected, try the 'Test Steam Overlay' button\n" +
                            "4. Use Shift+Tab to manually open Steam overlay\n" +
                            "5. Check console for detailed Steam messages\n\n" +
                            "IMPORTANT: Steam overlay only works in built games, not in Unity Editor!\n" +
                            "This test uses Steam App ID 480 (Spacewar) for testing.";
        
        GUILayout.Label(instructions, infoStyle);
        
        GUILayout.EndVertical();
        GUILayout.EndArea();
        
        // Version info in bottom corner
        GUI.Label(new Rect(Screen.width - 200, Screen.height - 40, 190, 30), 
                  "Simple Steam UI v1.0", 
                  new GUIStyle(GUI.skin.label) { fontSize = 10, normal = { textColor = Color.gray }, alignment = TextAnchor.LowerRight });
    }
    
    public void TestSteamOverlay()
    {
        Debug.Log("[SteamTestUISimple] Testing Steam overlay...");
        
        if (!steamConnected)
        {
            Debug.LogWarning("[SteamTestUISimple] Steam not connected - cannot test overlay");
            return;
        }
        
        if (SteamUtils.IsOverlayEnabled())
        {
            Debug.Log("[SteamTestUISimple] Opening Steam overlay to store page");
            SteamFriends.ActivateGameOverlayToStore(new AppId_t(480), EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
            Debug.Log("[SteamTestUISimple] Overlay test executed - overlay will only show in built games!");
        }
        else
        {
            Debug.LogWarning("[SteamTestUISimple] Steam overlay is disabled in Steam settings");
        }
    }
    
    /// <summary>
    /// Toggle the simple GUI on/off
    /// </summary>
    public void ToggleGUI()
    {
        showSimpleGUI = !showSimpleGUI;
        Debug.Log($"[SteamTestUISimple] Simple GUI {(showSimpleGUI ? "enabled" : "disabled")}");
    }
    
    /// <summary>
    /// Enable/disable the simple GUI
    /// </summary>
    /// <param name="enabled">True to show GUI, false to hide</param>
    public void SetGUIEnabled(bool enabled)
    {
        showSimpleGUI = enabled;
        Debug.Log($"[SteamTestUISimple] Simple GUI {(showSimpleGUI ? "enabled" : "disabled")}");
    }
    
    public void ShutdownSteam()
    {
        Debug.Log("[SteamTestUISimple] Manual Steam shutdown requested...");
        SteamManager.ManualShutdown();
        
        // Refresh info after shutdown
        RefreshSteamInfo();
    }
}