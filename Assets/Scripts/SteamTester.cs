using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// SteamTester - A simple UI script to test Steam integration functionality.
/// This script provides buttons to test various Steam features like overlay, user info, etc.
/// Attach this to a GameObject with UI elements to test Steam functionality.
/// </summary>
public class SteamTester : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Button to test Steam overlay functionality")]
    public Button testOverlayButton;
    
    [Tooltip("Button to get Steam user information")]
    public Button getUserInfoButton;
    
    [Tooltip("Text component to display Steam status and information")]
    public TextMeshProUGUI statusText;
    
    [Tooltip("Text component to display detailed Steam user information")]
    public TextMeshProUGUI userInfoText;

    private void Start()
    {
        InitializeUI();
        UpdateSteamStatus();
    }

    private void InitializeUI()
    {
        // Setup button listeners
        if (testOverlayButton != null)
        {
            testOverlayButton.onClick.AddListener(TestSteamOverlay);
        }

        if (getUserInfoButton != null)
        {
            getUserInfoButton.onClick.AddListener(GetSteamUserInfo);
        }

        // Update button interactability based on Steam status
        bool steamInitialized = SteamManager.Initialized;
        
        if (testOverlayButton != null)
        {
            testOverlayButton.interactable = steamInitialized;
        }
        
        if (getUserInfoButton != null)
        {
            getUserInfoButton.interactable = steamInitialized;
        }
    }

    private void UpdateSteamStatus()
    {
        if (statusText != null)
        {
            if (SteamManager.Initialized)
            {
                statusText.text = "Steam Status: <color=green>CONNECTED</color>\nReady to test Steam features!";
                statusText.color = Color.white;
            }
            else
            {
                statusText.text = "Steam Status: <color=red>DISCONNECTED</color>\nMake sure Steam is running and restart the game through Steam.";
                statusText.color = Color.red;
            }
        }
    }

    public void TestSteamOverlay()
    {
        Debug.Log("[SteamTester] Testing Steam overlay...");
        
        if (SteamManager.Initialized)
        {
            SteamManager.Instance.TestSteamOverlay();
            UpdateStatusMessage("Tested Steam overlay - check console for details!");
        }
        else
        {
            UpdateStatusMessage("Cannot test overlay - Steam not initialized!");
        }
    }

    public void GetSteamUserInfo()
    {
        Debug.Log("[SteamTester] Getting Steam user information...");
        
        if (SteamManager.Initialized)
        {
            string userInfo = SteamManager.Instance.GetSteamUserInfo();
            
            if (userInfoText != null)
            {
                userInfoText.text = userInfo;
            }
            
            UpdateStatusMessage("Steam user info retrieved successfully!");
            Debug.Log("[SteamTester] " + userInfo);
        }
        else
        {
            UpdateStatusMessage("Cannot get user info - Steam not initialized!");
            
            if (userInfoText != null)
            {
                userInfoText.text = "Steam not available";
            }
        }
    }

    private void UpdateStatusMessage(string message)
    {
        if (statusText != null)
        {
            string steamStatus = SteamManager.Initialized ? "<color=green>CONNECTED</color>" : "<color=red>DISCONNECTED</color>";
            statusText.text = $"Steam Status: {steamStatus}\n{message}";
        }
    }

    private void Update()
    {
        // Update button states in case Steam connection changes
        bool steamInitialized = SteamManager.Initialized;
        
        if (testOverlayButton != null && testOverlayButton.interactable != steamInitialized)
        {
            testOverlayButton.interactable = steamInitialized;
        }
        
        if (getUserInfoButton != null && getUserInfoButton.interactable != steamInitialized)
        {
            getUserInfoButton.interactable = steamInitialized;
        }
    }

    private void OnGUI()
    {
        // Fallback GUI for testing if no UI components are assigned
        if (statusText == null && userInfoText == null)
        {
            GUILayout.BeginArea(new Rect(10, 10, 400, 300));
            
            string steamStatus = SteamManager.Initialized ? "CONNECTED" : "DISCONNECTED";
            GUILayout.Label($"Steam Status: {steamStatus}");
            
            if (SteamManager.Initialized)
            {
                if (GUILayout.Button("Test Steam Overlay"))
                {
                    TestSteamOverlay();
                }
                
                if (GUILayout.Button("Get Steam User Info"))
                {
                    GetSteamUserInfo();
                }
            }
            else
            {
                GUILayout.Label("Steam not initialized. Make sure Steam is running!");
            }
            
            GUILayout.EndArea();
        }
    }
}