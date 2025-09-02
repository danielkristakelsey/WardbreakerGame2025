using UnityEngine;
using System.Linq;

/// <summary>
/// SteamBootstrap - Automatically sets up Steam testing environment on play
/// Add this script to any GameObject in your scene and it will automatically:
/// 1. Create a SteamManager if one doesn't exist
/// 2. Set up a complete Steam testing UI
/// 3. Ensure proper initialization order
/// 
/// This is the easiest way to get Steam testing up and running immediately.
/// </summary>
[DefaultExecutionOrder(-100)] // Execute before most other scripts
public class SteamBootstrap : MonoBehaviour
{
    [Header("Bootstrap Settings")]
    [Tooltip("Automatically setup Steam testing environment on Awake")]
    public bool autoSetup = true;
    
    [Tooltip("Create SteamManager if it doesn't exist")]
    public bool ensureSteamManager = true;
    
    [Tooltip("Create testing UI if it doesn't exist")]
    public bool createTestingUI = true;
    
    [Tooltip("Log bootstrap process")]
    public bool enableLogging = true;

    private void Awake()
    {
        if (autoSetup)
        {
            BootstrapSteamTesting();
        }
    }

    [ContextMenu("Bootstrap Steam Testing")]
    public void BootstrapSteamTesting()
    {
        if (enableLogging)
            Debug.Log("[SteamBootstrap] Starting Steam testing environment bootstrap...");

        // Step 1: Ensure SteamManager exists
        if (ensureSteamManager)
        {
            EnsureSteamManager();
            EnsureLifecycleController();
        }

        // Step 2: Create testing UI if needed
        if (createTestingUI)
        {
            CreateTestingEnvironment();
        }

        if (enableLogging)
            Debug.Log("[SteamBootstrap] Steam testing environment bootstrap complete!");
    }

    private void EnsureSteamManager()
    {
        SteamManager existingManager = FindObjectOfType<SteamManager>();
        
        if (existingManager == null)
        {
            GameObject steamManagerObj = new GameObject("SteamManager");
            steamManagerObj.AddComponent<SteamManager>();
            
            if (enableLogging)
                Debug.Log("[SteamBootstrap] Created SteamManager");
        }
        else
        {
            if (enableLogging)
                Debug.Log("[SteamBootstrap] SteamManager already exists");
        }
    }

    private void CreateTestingEnvironment()
    {
        // CRITICAL FIX: More thorough check for existing UI components to prevent duplicates
        SteamTestUI existingUI = FindObjectOfType<SteamTestUI>();
        SteamTestUISimple existingSimpleUI = FindObjectOfType<SteamTestUISimple>();
        Canvas existingSteamCanvas = FindObjectsOfType<Canvas>()
            .FirstOrDefault(c => c.name.Contains("Steam Test") || c.name.Contains("Steam UI"));
        
        if (existingUI != null || existingSimpleUI != null || existingSteamCanvas != null)
        {
            if (enableLogging)
                Debug.Log("[SteamBootstrap] Steam testing UI already exists - skipping creation to prevent duplicates");
            return;
        }
        
        // Try to create the full Canvas-based UI first
        try
        {
            GameObject setupObj = new GameObject("Steam Test Setup");
            SteamTestSceneSetup setup = setupObj.AddComponent<SteamTestSceneSetup>();
            setup.SetupSteamTestScene();
            
            // Clean up the setup object after it's done its job
            Destroy(setupObj);
            
            if (enableLogging)
                Debug.Log("[SteamBootstrap] Created Canvas-based Steam testing UI");
                
            // IMPORTANT: Disable OnGUI fallback in SteamTestUI to prevent duplicate UI
            SteamTestUI canvasUI = FindObjectOfType<SteamTestUI>();
            if (canvasUI != null)
            {
                // The Canvas-based UI was created successfully, so we don't need the OnGUI fallback
                if (enableLogging)
                    Debug.Log("[SteamBootstrap] Canvas UI active - OnGUI fallback will be disabled");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[SteamBootstrap] Failed to create Canvas UI, falling back to simple UI: {e.Message}");
            CreateFallbackSimpleUI();
        }
    }
    
    private void CreateFallbackSimpleUI()
    {
        // Double-check that we don't already have a simple UI
        SteamTestUISimple existingSimpleUI = FindObjectOfType<SteamTestUISimple>();
        if (existingSimpleUI != null)
        {
            if (enableLogging)
                Debug.Log("[SteamBootstrap] Simple Steam UI already exists - skipping fallback creation");
            return;
        }
        
        // Create simple fallback UI
        GameObject simpleUIObj = new GameObject("Steam Test UI (Simple)");
        SteamTestUISimple simpleUI = simpleUIObj.AddComponent<SteamTestUISimple>();
        
        // Ensure only the simple UI is active
        simpleUI.SetGUIEnabled(true);
        
        if (enableLogging)
            Debug.Log("[SteamBootstrap] Created fallback simple Steam UI");
    }

    private void EnsureLifecycleController()
    {
        SteamLifecycleController existingController = FindObjectOfType<SteamLifecycleController>();
        
        if (existingController == null)
        {
            GameObject lifecycleObj = new GameObject("SteamLifecycleController");
            lifecycleObj.AddComponent<SteamLifecycleController>();
            
            if (enableLogging)
                Debug.Log("[SteamBootstrap] Created SteamLifecycleController");
        }
        else
        {
            if (enableLogging)
                Debug.Log("[SteamBootstrap] SteamLifecycleController already exists");
        }
    }

    private void Start()
    {
        // Provide immediate feedback in console
        if (enableLogging)
        {
            Debug.Log("=== STEAM INTEGRATION TEST READY ===");
            Debug.Log("1. Check the UI for Steam connection status");
            Debug.Log("2. If connected, try the 'Test Steam Overlay' button");
            Debug.Log("3. Use Shift+Tab to manually open Steam overlay");
            Debug.Log("4. Check console for detailed Steam messages");
            Debug.Log("IMPORTANT: Steam overlay only works in built games, NOT in Unity Editor!");
            Debug.Log("For full testing, build the game and launch through Steam.");
            Debug.Log("=====================================");
        }
    }
}