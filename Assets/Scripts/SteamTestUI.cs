using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Steamworks;

/// <summary>
/// SteamTestUI - Complete Steam testing interface with real-time status updates
/// This script creates a comprehensive UI for testing Steam integration including:
/// - Real-time connection status
/// - Steam user information display
/// - Overlay testing functionality
/// - Clear visual feedback for all Steam operations
/// Uses standard Unity UI Text instead of TextMeshPro for maximum compatibility
/// </summary>
public class SteamTestUI : MonoBehaviour
{
    [Header("UI Components")]
    [SerializeField] private Text connectionStatusText;
    [SerializeField] private Text steamUserInfoText;
    [SerializeField] private Text instructionsText;
    [SerializeField] private Button testOverlayButton;
    [SerializeField] private Button refreshInfoButton;
    [SerializeField] private Button forceClearStatusButton;
    [SerializeField] private Button shutdownSteamButton;
    [SerializeField] private Image connectionIndicator;
    
    [Header("Visual Settings")]
    [SerializeField] private Color connectedColor = Color.green;
    [SerializeField] private Color disconnectedColor = Color.red;
    [SerializeField] private float statusUpdateInterval = 1.0f;
    
    [Header("UI Control")]
    [SerializeField] private bool disableOnGUIFallback = false;
    
    private float lastStatusUpdate;
    private bool lastConnectionState;
    private bool hasValidCanvasUI = false;

    private void Start()
    {
        // CRITICAL FIX: Check for other SteamTestUI instances to prevent multiple overlapping UIs
        SteamTestUI[] allSteamTestUIs = FindObjectsOfType<SteamTestUI>();
        if (allSteamTestUIs.Length > 1)
        {
            Debug.LogWarning("[SteamTestUI] Multiple SteamTestUI instances detected! Destroying duplicate to prevent overlap.");
            // Keep the first one found, destroy others
            bool isFirst = true;
            foreach (SteamTestUI ui in allSteamTestUIs)
            {
                if (isFirst)
                {
                    isFirst = false;
                    continue;
                }
                
                if (ui == this)
                {
                    // This is a duplicate, destroy it
                    Destroy(gameObject);
                    return;
                }
            }
        }
        
        // Auto-find UI components if not assigned
        AutoFindUIComponents();
        
        // Check if we have valid Canvas UI components
        hasValidCanvasUI = (connectionStatusText != null || steamUserInfoText != null || 
                           testOverlayButton != null || instructionsText != null);
                           
        if (hasValidCanvasUI)
        {
            disableOnGUIFallback = true;
            Debug.Log("[SteamTestUI] Canvas UI components found - OnGUI fallback disabled");
        }
        else
        {
            Debug.Log("[SteamTestUI] No Canvas UI components found - OnGUI fallback enabled");
        }
        
        InitializeUI();
        SetupInstructions();
        UpdateSteamStatus();
        
        // Set up button listeners with debug logging
        Debug.Log("[SteamTestUI] Setting up button listeners...");
        
        if (testOverlayButton != null)
        {
            testOverlayButton.onClick.AddListener(TestSteamOverlay);
            Debug.Log("[SteamTestUI] Test Overlay Button listener added successfully");
        }
        else
        {
            Debug.LogWarning("[SteamTestUI] Test Overlay Button not found!");
        }
        
        if (refreshInfoButton != null)
        {
            refreshInfoButton.onClick.AddListener(RefreshSteamInfo);
            Debug.Log("[SteamTestUI] Refresh Info Button listener added successfully");
        }
        else
        {
            Debug.LogWarning("[SteamTestUI] Refresh Info Button not found!");
        }
            
        if (forceClearStatusButton != null)
        {
            forceClearStatusButton.onClick.AddListener(ForceClearSteamStatus);
            Debug.Log("[SteamTestUI] Force Clear Status Button listener added successfully");
        }
        else
        {
            Debug.LogWarning("[SteamTestUI] Force Clear Status Button not found!");
        }
            
        if (shutdownSteamButton != null)
        {
            shutdownSteamButton.onClick.AddListener(ShutdownSteam);
            Debug.Log("[SteamTestUI] Shutdown Steam Button listener added successfully");
        }
        else
        {
            Debug.LogWarning("[SteamTestUI] Shutdown Steam Button not found!");
        }
    }

    private void AutoFindUIComponents()
    {
        Debug.Log("[SteamTestUI] Auto-finding UI components...");
        
        // Auto-find components by name if not manually assigned
        if (connectionStatusText == null)
        {
            GameObject statusObj = GameObject.Find("Connection Status Text");
            if (statusObj != null)
            {
                connectionStatusText = statusObj.GetComponent<Text>();
                Debug.Log("[SteamTestUI] Found Connection Status Text component");
            }
            else
            {
                Debug.LogWarning("[SteamTestUI] Could not find 'Connection Status Text' GameObject");
            }
        }

        if (steamUserInfoText == null)
        {
            GameObject userInfoObj = GameObject.Find("User Info Section");
            if (userInfoObj != null)
            {
                steamUserInfoText = userInfoObj.GetComponent<Text>();
                Debug.Log("[SteamTestUI] Found User Info Section component");
            }
            else
            {
                Debug.LogWarning("[SteamTestUI] Could not find 'User Info Section' GameObject");
            }
        }

        if (instructionsText == null)
        {
            GameObject instructionsObj = GameObject.Find("Instructions Section");
            if (instructionsObj != null)
            {
                instructionsText = instructionsObj.GetComponent<Text>();
                Debug.Log("[SteamTestUI] Found Instructions Section component");
            }
            else
            {
                Debug.LogWarning("[SteamTestUI] Could not find 'Instructions Section' GameObject");
            }
        }

        if (testOverlayButton == null)
        {
            GameObject buttonObj = GameObject.Find("Test Overlay Button");
            if (buttonObj != null)
            {
                testOverlayButton = buttonObj.GetComponent<Button>();
                Debug.Log("[SteamTestUI] Found Test Overlay Button component");
            }
            else
            {
                Debug.LogWarning("[SteamTestUI] Could not find 'Test Overlay Button' GameObject");
            }
        }

        if (refreshInfoButton == null)
        {
            GameObject refreshObj = GameObject.Find("Refresh Info Button");
            if (refreshObj != null)
            {
                refreshInfoButton = refreshObj.GetComponent<Button>();
                Debug.Log("[SteamTestUI] Found Refresh Info Button component");
            }
            else
            {
                Debug.LogWarning("[SteamTestUI] Could not find 'Refresh Info Button' GameObject");
            }
        }
        
        if (forceClearStatusButton == null)
        {
            GameObject forceClearObj = GameObject.Find("Force Clear Status Button");
            if (forceClearObj != null)
            {
                forceClearStatusButton = forceClearObj.GetComponent<Button>();
                Debug.Log("[SteamTestUI] Found Force Clear Status Button component");
            }
            else
            {
                Debug.LogWarning("[SteamTestUI] Could not find 'Force Clear Status Button' GameObject");
            }
        }
        
        if (shutdownSteamButton == null)
        {
            GameObject shutdownObj = GameObject.Find("Shutdown Steam Button");
            if (shutdownObj != null)
            {
                shutdownSteamButton = shutdownObj.GetComponent<Button>();
                Debug.Log("[SteamTestUI] Found Shutdown Steam Button component");
            }
            else
            {
                Debug.LogWarning("[SteamTestUI] Could not find 'Shutdown Steam Button' GameObject");
            }
        }

        if (connectionIndicator == null)
        {
            GameObject indicatorObj = GameObject.Find("Connection Indicator");
            if (indicatorObj != null)
            {
                connectionIndicator = indicatorObj.GetComponent<Image>();
                Debug.Log("[SteamTestUI] Found Connection Indicator component");
            }
            else
            {
                Debug.LogWarning("[SteamTestUI] Could not find 'Connection Indicator' GameObject");
            }
        }
        
        Debug.Log("[SteamTestUI] Auto-find components completed");
        
        // Verify all GameObjects exist in the scene as a troubleshooting step
        VerifyAllGameObjectsExist();
        
        // Verify EventSystem exists (critical for UI button interactions)
        VerifyEventSystemExists();
    }
    
    private void VerifyAllGameObjectsExist()
    {
        Debug.Log("[SteamTestUI] Verifying all expected GameObjects exist in the scene...");
        
        string[] expectedObjects = {
            "Test Overlay Button",
            "Refresh Info Button", 
            "Force Clear Status Button",
            "Shutdown Steam Button",
            "Connection Status Text",
            "User Info Section",
            "Instructions Section",
            "Connection Indicator"
        };
        
        foreach (string objName in expectedObjects)
        {
            GameObject obj = GameObject.Find(objName);
            if (obj != null)
            {
                Debug.Log($"[SteamTestUI] ✓ Found GameObject: '{objName}'");
                
                // For buttons, also check if they have Button component
                if (objName.Contains("Button"))
                {
                    Button btn = obj.GetComponent<Button>();
                    if (btn != null)
                    {
                        Debug.Log($"[SteamTestUI] ✓ GameObject '{objName}' has Button component");
                        Debug.Log($"[SteamTestUI] ✓ Button '{objName}' interactable: {btn.interactable}");
                    }
                    else
                    {
                        Debug.LogError($"[SteamTestUI] ✗ GameObject '{objName}' missing Button component!");
                    }
                }
            }
            else
            {
                Debug.LogError($"[SteamTestUI] ✗ Missing GameObject: '{objName}'");
            }
        }
    }
    
    private void VerifyEventSystemExists()
    {
        EventSystem eventSystem = FindObjectOfType<EventSystem>();
        if (eventSystem != null)
        {
            Debug.Log("[SteamTestUI] ✓ EventSystem found - UI button interactions should work");
        }
        else
        {
            Debug.LogError("[SteamTestUI] ✗ No EventSystem found! Creating one now...");
            
            // Create EventSystem if missing (this is critical for button interactions)
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<StandaloneInputModule>();
            
            Debug.Log("[SteamTestUI] ✓ Created EventSystem - UI buttons should now work!");
        }
    }

    private void Update()
    {
        // Update status periodically to catch connection changes
        if (Time.time - lastStatusUpdate > statusUpdateInterval)
        {
            UpdateSteamStatus();
            lastStatusUpdate = Time.time;
        }
    }

    private void InitializeUI()
    {
        // Set up default text if components exist
        if (connectionStatusText != null)
            connectionStatusText.text = "Checking Steam connection...";
        
        if (steamUserInfoText != null)
            steamUserInfoText.text = "Loading Steam user information...";
    }

    private void SetupInstructions()
    {
        if (instructionsText != null)
        {
            instructionsText.text = "Steam Integration Test Instructions:\n\n" +
                                   "1. Make sure Steam is running on your computer\n" +
                                   "2. Check the connection status above\n" +
                                   "3. If connected, try the 'Test Steam Overlay' button\n" +
                                   "4. Use Shift+Tab to manually open Steam overlay\n" +
                                   "5. Check console for detailed Steam messages\n\n" +
                                   "Note: Steam overlay only works in built games, not in Unity Editor!\n" +
                                   "This test uses App ID 480 (Spacewar) for testing";
        }
    }

    private void UpdateSteamStatus()
    {
        bool steamConnected = SteamManager.Initialized;
        
        // Update connection status text
        if (connectionStatusText != null)
        {
            if (steamConnected)
            {
                connectionStatusText.text = "STEAM CONNECTED\nAPI initialized successfully";
                connectionStatusText.color = Color.green;
            }
            else
            {
                connectionStatusText.text = "STEAM DISCONNECTED\nMake sure Steam is running and restart through Steam";
                connectionStatusText.color = Color.red;
            }
        }

        // Update connection indicator
        if (connectionIndicator != null)
        {
            connectionIndicator.color = steamConnected ? connectedColor : disconnectedColor;
        }

        // Update button states
        if (testOverlayButton != null)
        {
            testOverlayButton.interactable = steamConnected;
        }

        if (refreshInfoButton != null)
        {
            refreshInfoButton.interactable = steamConnected;
        }
        
        if (forceClearStatusButton != null)
        {
            forceClearStatusButton.interactable = steamConnected;
        }
        
        if (shutdownSteamButton != null)
        {
            shutdownSteamButton.interactable = steamConnected;
        }

        // Update Steam user info
        UpdateSteamUserInfo();

        // Log status change
        if (lastConnectionState != steamConnected)
        {
            Debug.Log($"[SteamTestUI] Steam connection status changed: {(steamConnected ? "CONNECTED" : "DISCONNECTED")}");
            lastConnectionState = steamConnected;
        }
    }

    private void UpdateSteamUserInfo()
    {
        if (steamUserInfoText == null) return;

        if (SteamManager.Initialized)
        {
            try
            {
                string userInfo = "Steam User Information:\n\n";
                userInfo += $"Username: {SteamFriends.GetPersonaName()}\n";
                userInfo += $"Steam Level: {SteamUser.GetPlayerSteamLevel()}\n";
                userInfo += $"App ID: {SteamUtils.GetAppID()}\n";
                userInfo += $"Steam ID: {SteamUser.GetSteamID()}\n";
                userInfo += $"Overlay Enabled: {(SteamUtils.IsOverlayEnabled() ? "Yes" : "No")}\n";
                userInfo += $"Steam Running: {(SteamAPI.IsSteamRunning() ? "Yes" : "No")}";
                
                steamUserInfoText.text = userInfo;
                steamUserInfoText.color = Color.white;
            }
            catch (System.Exception e)
            {
                steamUserInfoText.text = $"Error retrieving Steam info:\n{e.Message}";
                steamUserInfoText.color = Color.red;
                Debug.LogError($"[SteamTestUI] Error getting Steam user info: {e.Message}");
            }
        }
        else
        {
            steamUserInfoText.text = "Steam not connected\n\nTo connect:\n1. Make sure Steam is running\n2. Launch this game through Steam\n3. Or restart Unity and try again";
            steamUserInfoText.color = Color.red;
        }
    }

    public void TestSteamOverlay()
    {
        Debug.Log("[SteamTestUI] *** TEST STEAM OVERLAY BUTTON CLICKED ***");
        Debug.Log("[SteamTestUI] Testing Steam overlay functionality...");
        
        if (!SteamManager.Initialized)
        {
            Debug.LogWarning("[SteamTestUI] Cannot test overlay - Steam not initialized!");
            return;
        }

        if (SteamUtils.IsOverlayEnabled())
        {
            Debug.Log("[SteamTestUI] Steam overlay is enabled - opening store page for Spacewar");
            
            // Open the Steam overlay to the store page for the current app (Spacewar 480)
            SteamFriends.ActivateGameOverlayToStore(new AppId_t(480), EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
            
            // Also demonstrate opening different overlay sections
            Debug.Log("[SteamTestUI] You can also use Shift+Tab to manually open the overlay");
            
            // Update status
            if (connectionStatusText != null)
            {
                connectionStatusText.text = "STEAM CONNECTED\nOverlay test executed - check for overlay popup!\n(Only works in built games, not in Unity Editor)";
                connectionStatusText.color = Color.green;
            }
        }
        else
        {
            Debug.LogWarning("[SteamTestUI] Steam overlay is disabled! Enable it in Steam settings.");
            
            if (connectionStatusText != null)
            {
                connectionStatusText.text = "STEAM CONNECTED\nOverlay is disabled - check Steam settings";
                connectionStatusText.color = Color.yellow;
            }
        }
    }

    public void RefreshSteamInfo()
    {
        Debug.Log("[SteamTestUI] *** REFRESH INFO BUTTON CLICKED ***");
        Debug.Log("[SteamTestUI] Refreshing Steam information...");
        UpdateSteamStatus();
    }
    
    public void ShutdownSteam()
    {
        Debug.Log("[SteamTestUI] *** SHUTDOWN STEAM BUTTON CLICKED ***");
        Debug.Log("[SteamTestUI] Manual Steam shutdown requested...");
        Debug.Log("[SteamTestUI] This will terminate the Steam API connection and should clear your Steam playing status.");
        
        SteamManager.ManualShutdown();
        
        // Update UI after shutdown
        Invoke(nameof(RefreshSteamInfo), 0.5f);
        
        Debug.Log("[SteamTestUI] Steam shutdown complete - your Steam status should now be cleared!");
    }
    
    public void ForceClearSteamStatus()
    {
        Debug.Log("[SteamTestUI] *** FORCE CLEAR STATUS BUTTON CLICKED ***");
        Debug.Log("[SteamTestUI] Force clearing Steam status requested...");
        Debug.Log("[SteamTestUI] This will attempt to clear your Steam 'playing' status without fully shutting down Steam API.");
        
        SteamManager.ForceClearSteamStatus();
        
        // Update UI after clearing
        Invoke(nameof(RefreshSteamInfo), 0.5f);
        
        Debug.Log("[SteamTestUI] Force clear status complete - check your Steam profile to verify status was cleared!");
    }

    // Method to test different overlay features
    public void TestOverlayFeatures()
    {
        if (!SteamManager.Initialized || !SteamUtils.IsOverlayEnabled())
        {
            Debug.LogWarning("[SteamTestUI] Cannot test overlay features - Steam not properly initialized or overlay disabled");
            return;
        }

        Debug.Log("[SteamTestUI] Testing various overlay features...");
        
        // Test opening friends list
        SteamFriends.ActivateGameOverlay("Friends");
    }

    private void OnGUI()
    {
        // Only show OnGUI fallback if Canvas UI is not available and fallback is not disabled
        if (!disableOnGUIFallback && !hasValidCanvasUI)
        {
            GUILayout.BeginArea(new Rect(10, 10, 500, 400));
            GUILayout.BeginVertical();
            
            // Title
            GUILayout.Label("STEAM INTEGRATION TEST (OnGUI Fallback)", new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold });
            GUILayout.Space(10);
            
            // Connection status
            bool connected = SteamManager.Initialized;
            GUI.color = connected ? Color.green : Color.red;
            GUILayout.Label($"Steam Status: {(connected ? "CONNECTED" : "DISCONNECTED")}");
            GUI.color = Color.white;
            
            GUILayout.Space(10);
            
            if (connected)
            {
                // User info
                GUILayout.Label($"User: {SteamFriends.GetPersonaName()}");
                GUILayout.Label($"Level: {SteamUser.GetPlayerSteamLevel()}");
                GUILayout.Label($"App ID: {SteamUtils.GetAppID()}");
                GUILayout.Label($"Overlay Enabled: {SteamUtils.IsOverlayEnabled()}");
                
                GUILayout.Space(10);
                
                // Test buttons
                if (GUILayout.Button("Test Steam Overlay"))
                {
                    TestSteamOverlay();
                }
                
                if (GUILayout.Button("Refresh Info"))
                {
                    RefreshSteamInfo();
                }
                
                if (GUILayout.Button("Shutdown Steam API"))
                {
                    ShutdownSteam();
                }
                
                if (GUILayout.Button("Force Clear Steam Status"))
                {
                    ForceClearSteamStatus();
                }
            }
            else
            {
                GUILayout.Label("Make sure Steam is running and restart the game through Steam!");
            }
            
            GUILayout.EndVertical();
            GUILayout.EndArea();
        }
    }
}