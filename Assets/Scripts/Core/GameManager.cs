using UnityEngine;
using UnityEngine.SceneManagement;
using Steamworks;
using System;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Wardbreaker.Core
{
    public enum GameMode
    {
        None,
        Singleplayer,
        Host,
        Client
    }

    /// <summary>
    /// Central game manager that persists across all scenes
    /// Tracks game mode, manages scene transitions, and coordinates with Steam
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private static GameManager instance;
        public static GameManager Instance
        {
            get
            {
                if (instance == null)
                {
                    GameObject go = new GameObject("GameManager");
                    instance = go.AddComponent<GameManager>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("Game State")]
        private GameMode currentGameMode = GameMode.None;
        private CSteamID currentLobbyId;
        private bool isInGame = false;

        [Header("Scene Names")]
        public const string BOOTSTRAP_SCENE = "Bootstrap";
        public const string MAINMENU_SCENE = "MainMenu";
        public const string GAMEPLAY_SCENE = "GameplayTest";
        public const string LOADING_SCENE = "Loading"; // Optional loading screen

        // Events
        public static event Action<GameMode> OnGameModeChanged;
        public static event Action OnGameStarted;
        public static event Action OnGameEnded;
        public static event Action<CSteamID> OnLobbyCreated;
        public static event Action<CSteamID> OnLobbyJoined;

        public GameMode CurrentGameMode => currentGameMode;
        public bool IsNetworked => currentGameMode == GameMode.Host || currentGameMode == GameMode.Client;
        public bool HasAuthority => currentGameMode != GameMode.Client;
        public bool IsInGame => isInGame;
        public CSteamID CurrentLobbyId => currentLobbyId;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            
            Debug.Log("[GameManager] Initialized");
        }

        /// <summary>
        /// Set the current game mode
        /// </summary>
        public void SetGameMode(GameMode mode)
        {
            if (currentGameMode != mode)
            {
                GameMode previousMode = currentGameMode;
                currentGameMode = mode;
                
                Debug.Log($"[GameManager] Game mode changed: {previousMode} → {mode}");
                
                OnGameModeChanged?.Invoke(mode);
                
                // Update Steam Rich Presence
                if (SteamManager.Initialized)
                {
                    UpdateSteamRichPresence();
                }
            }
        }

        /// <summary>
        /// Start a singleplayer game
        /// </summary>
        public void StartSingleplayerGame()
        {
            Debug.Log("[GameManager] Starting singleplayer game");
            SetGameMode(GameMode.Singleplayer);
            LoadGameplayScene();
        }

        /// <summary>
        /// Host a multiplayer game
        /// </summary>
        public void HostMultiplayerGame(int maxPlayers = 4)
        {
            if (!SteamManager.Initialized)
            {
                Debug.LogError("[GameManager] Cannot host game - Steam not initialized");
                return;
            }

            Debug.Log($"[GameManager] Creating lobby for {maxPlayers} players");
            SetGameMode(GameMode.Host);
            
            // This will be expanded with actual Steam lobby creation
            // For now, just transition to gameplay as host
            LoadGameplayScene();
        }

        /// <summary>
        /// Join a multiplayer game
        /// </summary>
        public void JoinMultiplayerGame(CSteamID lobbyId)
        {
            if (!SteamManager.Initialized)
            {
                Debug.LogError("[GameManager] Cannot join game - Steam not initialized");
                return;
            }

            Debug.Log($"[GameManager] Joining lobby: {lobbyId}");
            SetGameMode(GameMode.Client);
            currentLobbyId = lobbyId;
            
            // This will be expanded with actual Steam lobby joining
            // For now, just transition to gameplay as client
            LoadGameplayScene();
        }

        /// <summary>
        /// Return to main menu
        /// </summary>
        public void ReturnToMainMenu()
        {
            Debug.Log("[GameManager] Returning to main menu");
            
            // Clean up any network connections
            if (IsNetworked)
            {
                DisconnectFromGame();
            }
            
            SetGameMode(GameMode.None);
            isInGame = false;
            
            SceneManager.LoadScene(MAINMENU_SCENE);
        }

        /// <summary>
        /// Load the gameplay scene
        /// </summary>
        private void LoadGameplayScene()
        {
            isInGame = true;
            OnGameStarted?.Invoke();
            
            // Could add loading screen here
            SceneManager.LoadScene(GAMEPLAY_SCENE);
        }

        /// <summary>
        /// Disconnect from current game
        /// </summary>
        private void DisconnectFromGame()
        {
            if (currentLobbyId.IsValid())
            {
                // Leave Steam lobby
                if (SteamManager.Initialized)
                {
                    SteamMatchmaking.LeaveLobby(currentLobbyId);
                }
                currentLobbyId = CSteamID.Nil;
            }
            
            OnGameEnded?.Invoke();
        }

        /// <summary>
        /// Update Steam Rich Presence based on game state
        /// </summary>
        private void UpdateSteamRichPresence()
        {
            if (!SteamManager.Initialized)
                return;

            switch (currentGameMode)
            {
                case GameMode.Singleplayer:
                    SteamFriends.SetRichPresence("steam_display", "#Status_Singleplayer");
                    SteamFriends.SetRichPresence("gamemode", "Solo Adventure");
                    break;
                    
                case GameMode.Host:
                    SteamFriends.SetRichPresence("steam_display", "#Status_Hosting");
                    SteamFriends.SetRichPresence("gamemode", "Hosting Co-Op");
                    break;
                    
                case GameMode.Client:
                    SteamFriends.SetRichPresence("steam_display", "#Status_InGame");
                    SteamFriends.SetRichPresence("gamemode", "Co-Op Adventure");
                    break;
                    
                default:
                    SteamFriends.SetRichPresence("steam_display", "#Status_MainMenu");
                    SteamFriends.SetRichPresence("gamemode", "Main Menu");
                    break;
            }
        }

        /// <summary>
        /// Quit the game properly
        /// </summary>
        public void QuitGame()
        {
            Debug.Log("[GameManager] Quitting game");
            
            if (IsNetworked)
            {
                DisconnectFromGame();
            }
            
            #if UNITY_EDITOR
                EditorApplication.isPlaying = false;
            #else
                Application.Quit();
            #endif
        }
    }
}