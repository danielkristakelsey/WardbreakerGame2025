using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace Wardbreaker.Core
{
    /// <summary>
    /// Bootstrap script that initializes core systems when a scene loads
    /// Place this in every scene to ensure proper initialization
    /// </summary>
    public class SceneBootstrap : MonoBehaviour
    {
        [Header("Scene Configuration")]
        [SerializeField] private bool isBootstrapScene = false;
        [SerializeField] private bool autoTransitionToMainMenu = false;
        [SerializeField] private float bootstrapDelay = 0.5f;
        
        [Header("Required Systems")]
        [SerializeField] private bool requiresSteam = true;
        [SerializeField] private bool requiresGameManager = true;
        [SerializeField] private bool requiresAudioManager = true;
        
        [Header("Scene Music")]
        [SerializeField] private AudioClip sceneMusic;
        [SerializeField] private float musicVolume = 0.7f;
        
        private void Awake()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            Debug.Log($"[SceneBootstrap] Initializing scene: {sceneName}");
            
            // Initialize required systems
            InitializeSystems();
            
            // Handle bootstrap scene special case
            if (isBootstrapScene)
            {
                HandleBootstrapScene();
            }
            else
            {
                HandleRegularScene();
            }
        }
        
        private void InitializeSystems()
        {
            // Ensure GameManager exists
            if (requiresGameManager && GameManager.Instance == null)
            {
                Debug.Log("[SceneBootstrap] Creating GameManager");
                var gameManager = new GameObject("GameManager").AddComponent<GameManager>();
            }
            
            // Ensure SteamManager exists
            if (requiresSteam && SteamManager.Instance == null)
            {
                Debug.Log("[SceneBootstrap] Creating SteamManager");
                var steamManager = new GameObject("SteamManager").AddComponent<SteamManager>();
            }
            
            // Ensure AudioManager exists (if you have one)
            if (requiresAudioManager)
            {
                // This would create your audio manager
                // For now, just a placeholder
                EnsureAudioManager();
            }
        }
        
        private void HandleBootstrapScene()
        {
            Debug.Log("[SceneBootstrap] Bootstrap scene detected - initializing core systems");
            
            // This is the first scene that loads
            // Initialize all persistent systems here
            
            if (autoTransitionToMainMenu)
            {
                StartCoroutine(TransitionToMainMenu());
            }
        }
        
        private void HandleRegularScene()
        {
            // Regular scene initialization
            string sceneName = SceneManager.GetActiveScene().name;
            
            // Play scene-specific music if configured
            if (sceneMusic != null && requiresAudioManager)
            {
                PlaySceneMusic();
            }
            
            // Handle scene-specific setup based on game mode
            if (GameManager.Instance != null)
            {
                var gameMode = GameManager.Instance.CurrentGameMode;
                Debug.Log($"[SceneBootstrap] Scene '{sceneName}' loaded in {gameMode} mode");
                
                // Scene-specific initialization based on game mode
                switch (sceneName)
                {
                    case "GameplayTest":
                        InitializeGameplayScene(gameMode);
                        break;
                        
                    case "MainMenu":
                        InitializeMainMenuScene();
                        break;
                }
            }
        }
        
        private void InitializeGameplayScene(GameMode mode)
        {
            Debug.Log($"[SceneBootstrap] Initializing gameplay scene in {mode} mode");
            
            switch (mode)
            {
                case GameMode.Singleplayer:
                    // Initialize single-player specific components
                    Debug.Log("[SceneBootstrap] Setting up singleplayer game");
                    break;
                    
                case GameMode.Host:
                    // Initialize host-specific components
                    Debug.Log("[SceneBootstrap] Setting up multiplayer host");
                    break;
                    
                case GameMode.Client:
                    // Initialize client-specific components
                    Debug.Log("[SceneBootstrap] Setting up multiplayer client");
                    break;
            }
        }
        
        private void InitializeMainMenuScene()
        {
            Debug.Log("[SceneBootstrap] Main menu scene initialized");
            
            // Ensure we're in None mode when at main menu
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameMode(GameMode.None);
            }
        }
        
        private IEnumerator TransitionToMainMenu()
        {
            Debug.Log($"[SceneBootstrap] Transitioning to main menu in {bootstrapDelay} seconds");
            
            yield return new WaitForSeconds(bootstrapDelay);
            
            SceneManager.LoadScene(GameManager.MAINMENU_SCENE);
        }
        
        private void EnsureAudioManager()
        {
            // Placeholder for audio manager
            // You can implement this when you need audio
            GameObject audioManager = GameObject.Find("AudioManager");
            if (audioManager == null)
            {
                // Create basic audio manager if needed
                Debug.Log("[SceneBootstrap] Audio manager placeholder created");
            }
        }
        
        private void PlaySceneMusic()
        {
            // Placeholder for playing scene music
            Debug.Log($"[SceneBootstrap] Would play scene music: {sceneMusic.name}");
        }
    }
}