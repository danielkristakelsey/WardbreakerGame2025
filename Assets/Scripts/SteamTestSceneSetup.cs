using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Linq;

/// <summary>
/// SteamTestSceneSetup - Automatically sets up a complete Steam testing scene
/// This script creates all necessary UI components and GameObjects for testing Steam integration
/// Add this to an empty GameObject and it will create the entire testing interface
/// </summary>
public class SteamTestSceneSetup : MonoBehaviour
{
    [Header("Auto Setup Settings")]
    [SerializeField] private bool setupOnAwake = true;
    [SerializeField] private bool createSteamManager = true;
    
    private void Awake()
    {
        if (setupOnAwake)
        {
            SetupSteamTestScene();
        }
    }

    [ContextMenu("Setup Steam Test Scene")]
    public void SetupSteamTestScene()
    {
        Debug.Log("[SteamTestSceneSetup] Setting up Steam test scene...");
        
        // 1. Create or find SteamManager
        if (createSteamManager)
        {
            CreateSteamManager();
        }
        
        // 2. Create EventSystem (required for UI button interactions)
        CreateEventSystem();
        
        // 3. Create UI Canvas and components
        CreateTestingUI();
        
        Debug.Log("[SteamTestSceneSetup] Steam test scene setup complete!");
    }
    
    private void CreateSteamManager()
    {
        // Check if SteamManager already exists
        SteamManager existingManager = FindObjectOfType<SteamManager>();
        if (existingManager != null)
        {
            Debug.Log("[SteamTestSceneSetup] SteamManager already exists in scene");
            return;
        }
        
        // Create SteamManager GameObject
        GameObject steamManagerObj = new GameObject("SteamManager");
        steamManagerObj.AddComponent<SteamManager>();
        
        Debug.Log("[SteamTestSceneSetup] Created SteamManager GameObject");
    }
    
    private void CreateEventSystem()
    {
        // Check if EventSystem already exists
        EventSystem existingEventSystem = FindObjectOfType<EventSystem>();
        if (existingEventSystem != null)
        {
            Debug.Log("[SteamTestSceneSetup] EventSystem already exists in scene");
            return;
        }
        
        // Create EventSystem GameObject
        GameObject eventSystemObj = new GameObject("EventSystem");
        eventSystemObj.AddComponent<EventSystem>();
        eventSystemObj.AddComponent<StandaloneInputModule>();
        
        Debug.Log("[SteamTestSceneSetup] Created EventSystem - UI buttons should now respond to clicks");
    }
    
    private void CreateTestingUI()
    {
        // CRITICAL FIX: Check for existing Steam UI components first to prevent duplicates
        SteamTestUI existingUI = FindObjectOfType<SteamTestUI>();
        if (existingUI != null)
        {
            Debug.Log("[SteamTestSceneSetup] Steam Test UI already exists - skipping creation to prevent duplicates");
            return;
        }
        
        // Check for existing Steam-related Canvas to prevent duplicates
        Canvas existingSteamCanvas = FindObjectsOfType<Canvas>()
            .FirstOrDefault(c => c.name.Contains("Steam Test") || c.name.Contains("Steam UI"));
        
        if (existingSteamCanvas != null)
        {
            Debug.Log("[SteamTestSceneSetup] Steam Test Canvas already exists - skipping creation to prevent duplicates");
            return;
        }
        
        // Check if any Canvas already exists
        Canvas existingCanvas = FindObjectOfType<Canvas>();
        GameObject canvasObj;
        
        if (existingCanvas == null)
        {
            // Create Canvas
            canvasObj = new GameObject("Steam Test Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            
            // Add CanvasScaler
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            
            // Add GraphicRaycaster
            canvasObj.AddComponent<GraphicRaycaster>();
            
            Debug.Log("[SteamTestSceneSetup] Created new Canvas for Steam testing");
        }
        else
        {
            canvasObj = existingCanvas.gameObject;
            Debug.Log("[SteamTestSceneSetup] Using existing Canvas for Steam testing");
        }
        
        // Create main panel
        GameObject mainPanel = CreatePanel(canvasObj.transform, "Steam Test Panel", new Vector2(800, 600));
        
        // Create header
        CreateHeader(mainPanel.transform);
        
        // Create connection status section
        GameObject connectionStatus = CreateConnectionStatusSection(mainPanel.transform);
        
        // Create user info section
        GameObject userInfoSection = CreateUserInfoSection(mainPanel.transform);
        
        // Create button section
        GameObject buttonSection = CreateButtonSection(mainPanel.transform);
        
        // Create instructions section
        GameObject instructionsSection = CreateInstructionsSection(mainPanel.transform);
        
        // Add the SteamTestUI component to the main panel
        SteamTestUI testUI = mainPanel.AddComponent<SteamTestUI>();
        
        // Wire up the UI components
        WireUpUIComponents(testUI, connectionStatus, userInfoSection, buttonSection, instructionsSection);
    }
    
    private GameObject CreatePanel(Transform parent, string name, Vector2 size)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent);
        
        RectTransform rectTransform = panel.AddComponent<RectTransform>();
        rectTransform.sizeDelta = size;
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        
        Image image = panel.AddComponent<Image>();
        image.color = new Color(0.1f, 0.1f, 0.1f, 0.9f);
        
        return panel;
    }
    
    private void CreateHeader(Transform parent)
    {
        GameObject header = new GameObject("Header");
        header.transform.SetParent(parent);
        
        RectTransform rectTransform = header.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0, 1);
        rectTransform.anchorMax = new Vector2(1, 1);
        rectTransform.pivot = new Vector2(0.5f, 1);
        rectTransform.anchoredPosition = new Vector2(0, -10);
        rectTransform.sizeDelta = new Vector2(-20, 50);
        
        Text text = header.AddComponent<Text>();
        text.text = "STEAM INTEGRATION TEST";
        text.fontSize = 24;
        text.fontStyle = FontStyle.Bold;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
    
    private GameObject CreateConnectionStatusSection(Transform parent)
    {
        GameObject section = new GameObject("Connection Status Section");
        section.transform.SetParent(parent);
        
        RectTransform rectTransform = section.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0, 0.7f);
        rectTransform.anchorMax = new Vector2(1, 0.95f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.anchoredPosition = Vector2.zero;
        rectTransform.sizeDelta = new Vector2(-20, 0);
        
        // Connection indicator (colored circle)
        GameObject indicator = new GameObject("Connection Indicator");
        indicator.transform.SetParent(section.transform);
        
        RectTransform indRect = indicator.AddComponent<RectTransform>();
        indRect.anchorMin = new Vector2(0, 0.5f);
        indRect.anchorMax = new Vector2(0, 0.5f);
        indRect.pivot = new Vector2(0, 0.5f);
        indRect.anchoredPosition = new Vector2(10, 0);
        indRect.sizeDelta = new Vector2(20, 20);
        
        Image indImage = indicator.AddComponent<Image>();
        indImage.color = Color.red;
        indImage.sprite = CreateCircleSprite();
        
        // Connection status text
        GameObject statusText = new GameObject("Connection Status Text");
        statusText.transform.SetParent(section.transform);
        
        RectTransform statusRect = statusText.AddComponent<RectTransform>();
        statusRect.anchorMin = new Vector2(0, 0);
        statusRect.anchorMax = new Vector2(1, 1);
        statusRect.pivot = new Vector2(0, 0.5f);
        statusRect.anchoredPosition = new Vector2(40, 0);
        statusRect.sizeDelta = new Vector2(-50, 0);
        
        Text statusTextComp = statusText.AddComponent<Text>();
        statusTextComp.text = "Checking Steam connection...";
        statusTextComp.fontSize = 16;
        statusTextComp.color = Color.white;
        statusTextComp.alignment = TextAnchor.MiddleLeft;
        statusTextComp.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        
        // Store references
        section.GetComponent<RectTransform>().GetComponent<Transform>().Find("Connection Indicator").GetComponent<Image>();
        
        return section;
    }
    
    private GameObject CreateUserInfoSection(Transform parent)
    {
        GameObject section = new GameObject("User Info Section");
        section.transform.SetParent(parent);
        
        RectTransform rectTransform = section.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0, 0.4f);
        rectTransform.anchorMax = new Vector2(0.6f, 0.65f);
        rectTransform.pivot = new Vector2(0, 0);
        rectTransform.anchoredPosition = new Vector2(10, 0);
        rectTransform.sizeDelta = Vector2.zero;
        
        Text text = section.AddComponent<Text>();
        text.text = "Loading Steam user information...";
        text.fontSize = 12;
        text.color = Color.white;
        text.alignment = TextAnchor.UpperLeft;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        
        return section;
    }
    
    private GameObject CreateButtonSection(Transform parent)
    {
        GameObject section = new GameObject("Button Section");
        section.transform.SetParent(parent);
        
        RectTransform rectTransform = section.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.65f, 0.4f);
        rectTransform.anchorMax = new Vector2(1, 0.65f);
        rectTransform.pivot = new Vector2(0, 0);
        rectTransform.anchoredPosition = new Vector2(-10, 0);
        rectTransform.sizeDelta = Vector2.zero;
        
        // Create buttons vertically
        CreateButton(section.transform, "Test Overlay Button", "Test Steam Overlay", new Vector2(0, 120));
        CreateButton(section.transform, "Refresh Info Button", "Refresh Info", new Vector2(0, 80));
        CreateButton(section.transform, "Force Clear Status Button", "Force Clear Status", new Vector2(0, 40));
        CreateButton(section.transform, "Shutdown Steam Button", "Shutdown Steam API", new Vector2(0, 0));
        
        return section;
    }
    
    private GameObject CreateButton(Transform parent, string name, string buttonText, Vector2 position)
    {
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.SetParent(parent);
        
        RectTransform rectTransform = buttonObj.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0, 1);
        rectTransform.anchorMax = new Vector2(1, 1);
        rectTransform.pivot = new Vector2(0.5f, 1);
        rectTransform.anchoredPosition = position;
        rectTransform.sizeDelta = new Vector2(0, 35);
        
        Image image = buttonObj.AddComponent<Image>();
        image.color = new Color(0.2f, 0.4f, 0.8f, 1f);
        
        Button button = buttonObj.AddComponent<Button>();
        button.image = image;
        
        // Set up button color transitions for visual feedback
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.2f, 0.4f, 0.8f, 1f);
        colors.highlightedColor = new Color(0.3f, 0.5f, 0.9f, 1f);
        colors.pressedColor = new Color(0.1f, 0.3f, 0.7f, 1f);
        colors.selectedColor = new Color(0.25f, 0.45f, 0.85f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.1f;
        button.colors = colors;
        
        // Add debug logging to verify button clicks
        button.onClick.AddListener(() => {
            Debug.Log($"[SteamTestSceneSetup] Button '{name}' clicked! This confirms button interaction is working.");
        });
        
        // Button text
        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(buttonObj.transform);
        
        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.sizeDelta = Vector2.zero;
        textRect.anchoredPosition = Vector2.zero;
        
        Text text = textObj.AddComponent<Text>();
        text.text = buttonText;
        text.fontSize = 12;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        
        Debug.Log($"[SteamTestSceneSetup] Created button '{name}' with visual feedback and debug logging");
        
        return buttonObj;
    }
    
    private GameObject CreateInstructionsSection(Transform parent)
    {
        GameObject section = new GameObject("Instructions Section");
        section.transform.SetParent(parent);
        
        RectTransform rectTransform = section.AddComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0, 0);
        rectTransform.anchorMax = new Vector2(1, 0.35f);
        rectTransform.pivot = new Vector2(0, 0);
        rectTransform.anchoredPosition = new Vector2(10, 10);
        rectTransform.sizeDelta = new Vector2(-20, -10);
        
        Text text = section.AddComponent<Text>();
        text.text = "Loading instructions...";
        text.fontSize = 11;
        text.color = Color.white;
        text.alignment = TextAnchor.UpperLeft;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        
        return section;
    }
    
    private void WireUpUIComponents(SteamTestUI testUI, GameObject connectionSection, GameObject userInfoSection, GameObject buttonSection, GameObject instructionsSection)
    {
        // Use reflection or find components by name since we can't directly assign SerializeField at runtime
        // We'll set these up through the SteamTestUI script's Start method instead
        
        // The SteamTestUI script will find these components by name in its Start method
        Debug.Log("[SteamTestSceneSetup] UI components created and will be automatically wired up by SteamTestUI");
    }
    
    private Sprite CreateCircleSprite()
    {
        // Create a simple white circle texture
        Texture2D texture = new Texture2D(32, 32);
        Color[] colors = new Color[32 * 32];
        
        Vector2 center = new Vector2(16, 16);
        float radius = 14f;
        
        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 32; y++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center);
                colors[y * 32 + x] = distance <= radius ? Color.white : Color.clear;
            }
        }
        
        texture.SetPixels(colors);
        texture.Apply();
        
        return Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f));
    }
}