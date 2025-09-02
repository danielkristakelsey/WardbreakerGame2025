using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Steamworks;
using Steamworks.Data;
using System.Threading.Tasks;
using System.Collections.Generic;
using Wardbreaker.Core;
using Wardbreaker.Settings;
using Wardbreaker.Networking;
using WardbreakerGame.Networking;
using UnityEngine.SceneManagement;

namespace Wardbreaker.UI
{
    /// <summary>
    /// Unified Main Menu Controller - handles all main menu navigation and Steam lobby integration
    /// Consolidated architecture for cleaner UI management
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [Header("Main Menu Panels")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private GameObject gameModePanel;
        [SerializeField] private GameObject multiplayerOptionsPanel;
        
        [Header("Lobby UI Panels")]
        [SerializeField] private GameObject lobbyPanel;
        [SerializeField] private GameObject joinLobbyPopupPanel;
        
        [Header("Join Lobby Popup")]
        [SerializeField] private TMPro.TMP_InputField lobbyIdInputField;
        [SerializeField] private Button confirmJoinButton;
        [SerializeField] private Button cancelJoinPopupButton;
        
        [Header("Main Panel Buttons")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        
        [Header("Game Mode Panel")]
        [SerializeField] private Button soloButton;
        [SerializeField] private Button coopButton;
        [SerializeField] private Button gameModeBackButton;
        
        [Header("Multiplayer Options Panel")]
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button multiplayerBackButton;
        
        [Header("Status Display")]
        [SerializeField] private TextMeshProUGUI steamStatusText;
        [SerializeField] private UnityEngine.UI.Image steamStatusBubble;
        
        [Header("Settings Integration")]
        [SerializeField] private SettingsUIController settingsUIController;
        
        [Header("Lobby Management UI")]
        [SerializeField] private TMPro.TextMeshProUGUI lobbyIdText;
        [SerializeField] private Button copyLobbyIdButton;
        [SerializeField] private Button inviteFriendsButton;
        [SerializeField] private Button startGameButton;
        [SerializeField] private Button leaveLobbyButton;
        
        [Header("Player Display (4 slots)")]
        [SerializeField] private PlayerLobbyRow[] playerRows = new PlayerLobbyRow[4];
        
        [Header("Debug")]
        [SerializeField] private bool debugLogging = false;
        
        // Component references
        private SimpleSteamLobby steamLobby;
        private CustomNetworkManager networkManager;
        
        private void Start()
        {
            // Get component references
            steamLobby = SimpleSteamLobby.Instance;
            networkManager = CustomNetworkManager.Instance;
            
            SetupButtonListeners();
            SetupLobbyEventCallbacks();
            SetupSteamCallbacks();
            ShowPanel(mainPanel);
            UpdateSteamStatus();
            UpdateLobbyUI();
            
            // Check for Steam launch parameters (friend joined via "Join Game")
            CheckSteamLaunchParameters();
        }
        
        private void SetupButtonListeners()
        {
            // Main Panel
            if (playButton) playButton.onClick.AddListener(OnPlayClicked);
            if (settingsButton) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (quitButton) quitButton.onClick.AddListener(OnQuitClicked);
            
            // Game Mode Panel
            if (soloButton) soloButton.onClick.AddListener(OnSoloClicked);
            if (coopButton) coopButton.onClick.AddListener(OnCoopClicked);
            if (gameModeBackButton) gameModeBackButton.onClick.AddListener(() => ShowPanel(mainPanel));
            
            // Multiplayer Options Panel
            if (hostButton) hostButton.onClick.AddListener(OnHostClicked);
            if (joinButton) joinButton.onClick.AddListener(OnJoinClicked);
            if (multiplayerBackButton) multiplayerBackButton.onClick.AddListener(() => ShowPanel(gameModePanel));
            
            // Join Lobby Popup
            if (confirmJoinButton) confirmJoinButton.onClick.AddListener(OnConfirmJoinClicked);
            if (cancelJoinPopupButton) cancelJoinPopupButton.onClick.AddListener(OnCancelJoinClicked);
            
            // Lobby Management
            if (copyLobbyIdButton) copyLobbyIdButton.onClick.AddListener(OnCopyLobbyIdClicked);
            if (inviteFriendsButton) inviteFriendsButton.onClick.AddListener(OnInviteFriendsClicked);
            if (startGameButton) startGameButton.onClick.AddListener(OnStartGameClicked);
            if (leaveLobbyButton) leaveLobbyButton.onClick.AddListener(OnLeaveLobbyClicked);
        }
        
        private void SetupLobbyEventCallbacks()
        {
            if (steamLobby != null)
            {
                steamLobby.OnLobbyCreated += OnLobbyCreated;
                steamLobby.OnLobbyJoined += OnLobbyJoined;
                steamLobby.OnLobbyLeft += OnLobbyLeft;
                steamLobby.OnPlayerJoinedLobby += OnPlayerJoinedLobby;
                steamLobby.OnPlayerLeftLobby += OnPlayerLeftLobby;
                steamLobby.OnGameStartRequested += OnGameStartRequested; // ISSUE FIX 5: Handle client game start
            }
        }
        
        /// <summary>
        /// STEAM JOIN GAME FIX: Setup Steam callbacks for "Join Game" functionality when game is already running
        /// </summary>
        private void SetupSteamCallbacks()
        {
            if (!SteamManager.Initialized) return;
            
            // Listen for Rich Presence "Join Game" requests (friends clicking "Join Game" button)
            Steamworks.SteamFriends.OnGameRichPresenceJoinRequested += OnGameRichPresenceJoinRequested;
            
            // Listen for direct lobby join requests
            Steamworks.SteamFriends.OnGameLobbyJoinRequested += OnGameLobbyJoinRequested;
            
            if (debugLogging)
            {
                Debug.Log("[MainMenu] Steam callbacks registered for Join Game functionality");
            }
        }
        
        private void ShowPanel(GameObject panelToShow)
        {
            // Hide all main menu panels
            if (mainPanel) mainPanel.SetActive(false);
            if (gameModePanel) gameModePanel.SetActive(false);
            if (multiplayerOptionsPanel) multiplayerOptionsPanel.SetActive(false);
            
            // Hide popup panels (they should be shown explicitly)
            if (joinLobbyPopupPanel) joinLobbyPopupPanel.SetActive(false);
            
            // Show requested panel (if not null)
            if (panelToShow != null) 
            {
                panelToShow.SetActive(true);
            }
            
            // Show lobby panel if in lobby (overlay style)
            UpdateLobbyUI();
        }
        
        private void ShowJoinLobbyPopup()
        {
            if (joinLobbyPopupPanel != null)
            {
                joinLobbyPopupPanel.SetActive(true);
                
                // Clear input field and focus
                if (lobbyIdInputField != null)
                {
                    lobbyIdInputField.text = "";
                    lobbyIdInputField.Select();
                    lobbyIdInputField.ActivateInputField();
                }
                
                if (debugLogging) Debug.Log("[MainMenu] Join lobby popup opened");
            }
        }
        
        private void HideJoinLobbyPopup()
        {
            if (joinLobbyPopupPanel != null)
            {
                joinLobbyPopupPanel.SetActive(false);
                if (debugLogging) Debug.Log("[MainMenu] Join lobby popup closed");
            }
        }
        
        private void UpdateSteamStatus()
        {
            if (SteamManager.Initialized)
            {
                if (steamStatusText != null)
                {
                    steamStatusText.text = $"Steam: {SteamClient.Name}";
                    steamStatusText.color = UnityEngine.Color.white;
                }
                
                if (steamStatusBubble != null)
                {
                    steamStatusBubble.color = UnityEngine.Color.green;
                }
            }
            else
            {
                if (steamStatusText != null)
                {
                    steamStatusText.text = "Steam: Offline";
                    steamStatusText.color = UnityEngine.Color.gray;
                }
                
                if (steamStatusBubble != null)
                {
                    steamStatusBubble.color = UnityEngine.Color.red;
                }
            }
        }
        
        private void UpdateLobbyUI()
        {
            bool inLobby = steamLobby != null && steamLobby.IsInLobby;
            bool isOwner = inLobby && steamLobby.IsLobbyOwner;
            
            // Show/hide lobby panel
            if (lobbyPanel != null) lobbyPanel.SetActive(inLobby);
            
            // ISSUE FIX 1: Hide main menu panels when in lobby to prevent overlap
            if (inLobby)
            {
                if (mainPanel) mainPanel.SetActive(false);
                if (gameModePanel) gameModePanel.SetActive(false);
                if (multiplayerOptionsPanel) multiplayerOptionsPanel.SetActive(false);
            }
            
            if (inLobby && steamLobby.CurrentLobby.HasValue)
            {
                // Update lobby info
                if (lobbyIdText != null)
                {
                    lobbyIdText.text = $"Lobby ID: {steamLobby.CurrentLobby.Value.Id}";
                }
                
                // Update player list with async profile picture loading
                UpdatePlayerList();
                
                // ISSUE FIX 3: Proper button authority handling
                if (startGameButton != null) 
                {
                    startGameButton.interactable = isOwner;
                    startGameButton.gameObject.SetActive(isOwner); // Hide button for clients
                }
                if (leaveLobbyButton != null) leaveLobbyButton.interactable = true;
                if (copyLobbyIdButton != null) copyLobbyIdButton.interactable = true;
                if (inviteFriendsButton != null) inviteFriendsButton.interactable = SteamManager.Initialized;
                
                // ISSUE FIX 4: Set Steam Rich Presence for lobby joinability
                UpdateSteamRichPresence();
            }
        }
        
        private void UpdatePlayerList()
        {
            if (playerRows == null || steamLobby == null) return;
            
            var members = steamLobby.LobbyMembers;
            var lobbyOwner = steamLobby.CurrentLobby.HasValue ? steamLobby.CurrentLobby.Value.Owner : (Steamworks.Friend?)null;
            
            // Update each of the 4 player rows
            for (int i = 0; i < playerRows.Length; i++)
            {
                if (playerRows[i] == null) continue;
                
                if (i < members.Count)
                {
                    // Show real player with async profile picture loading
                    bool isHost = lobbyOwner.HasValue && members[i].Id == lobbyOwner.Value.Id;
                    playerRows[i].SetPlayerWithProfilePicture(members[i], isHost, this);
                }
                else
                {
                    // Show default placeholder
                    playerRows[i].SetDefault(i + 1);
                }
            }
        }
        
        /// <summary>
        /// ISSUE FIX 4: Update Steam Rich Presence for lobby joinability
        /// </summary>
        private void UpdateSteamRichPresence()
        {
            if (!SteamManager.Initialized || steamLobby == null || !steamLobby.IsInLobby) return;
            
            if (steamLobby.CurrentLobby.HasValue)
            {
                var lobby = steamLobby.CurrentLobby.Value;
                
                // Set rich presence so friends can join
                Steamworks.SteamFriends.SetRichPresence("status", "In Lobby");
                Steamworks.SteamFriends.SetRichPresence("steam_display", "#Status_InLobby");
                Steamworks.SteamFriends.SetRichPresence("steam_player_group", lobby.Id.ToString());
                Steamworks.SteamFriends.SetRichPresence("steam_player_group_size", lobby.MemberCount.ToString());
                
                // CRITICAL: Set "connect" field to enable "Join Game" button in Steam friends list
                string connectString = $"+lobby {lobby.Id}";
                Steamworks.SteamFriends.SetRichPresence("connect", connectString);
                
                if (debugLogging)
                {
                    Debug.Log($"[MainMenu] Updated Steam Rich Presence for lobby {lobby.Id} with connect string: {connectString}");
                }
            }
        }
        
        /// <summary>
        /// Clear Steam Rich Presence when leaving lobby
        /// </summary>
        private void ClearSteamRichPresence()
        {
            if (!SteamManager.Initialized) return;
            
            Steamworks.SteamFriends.ClearRichPresence();
            
            if (debugLogging)
            {
                Debug.Log("[MainMenu] Cleared Steam Rich Presence");
            }
        }
        
        /// <summary>
        /// Check Steam launch parameters for "Join Game" functionality
        /// </summary>
        private async void CheckSteamLaunchParameters()
        {
            if (!SteamManager.Initialized) return;
            
            // Check for command line parameters from Steam launch
            string commandLine = Steamworks.SteamApps.CommandLine;
            if (!string.IsNullOrEmpty(commandLine))
            {
                if (debugLogging) Debug.Log($"[MainMenu] Steam command line: {commandLine}");
                
                // Parse lobby parameter format: "+lobby 123456789"
                if (commandLine.Contains("+lobby"))
                {
                    string[] parts = commandLine.Split(' ');
                    for (int i = 0; i < parts.Length - 1; i++)
                    {
                        if (parts[i] == "+lobby" && ulong.TryParse(parts[i + 1], out ulong lobbyId))
                        {
                            Debug.Log($"[MainMenu] Auto-joining lobby from Steam launch: {lobbyId}");
                            
                            // Auto-join the lobby
                            if (steamLobby != null)
                            {
                                Steamworks.SteamId steamLobbyId = new Steamworks.SteamId() { Value = lobbyId };
                                bool success = await steamLobby.JoinLobby(steamLobbyId);
                                
                                if (!success)
                                {
                                    Debug.LogError($"[MainMenu] Failed to auto-join lobby {lobbyId} from Steam launch");
                                }
                            }
                            break;
                        }
                    }
                }
            }
        }
        
        /// <summary>
        /// STEAM JOIN GAME FIX: Handle Rich Presence "Join Game" requests from Steam friends list
        /// This is called when friends click "Join Game" button from Steam overlay/friends list
        /// </summary>
        private async void OnGameRichPresenceJoinRequested(Steamworks.Friend friend, string connectString)
        {
            if (debugLogging)
            {
                Debug.Log($"[MainMenu] Rich Presence join requested by {friend.Name} with connect string: {connectString}");
            }
            
            // Check if player is in active gameplay - don't interrupt their session
            if (IsPlayerInActiveGameplay())
            {
                Debug.Log($"[MainMenu] Player is in active gameplay - ignoring join request from {friend.Name}");
                return;
            }
            
            // Parse the connect string to extract lobby ID
            await ProcessConnectString(connectString);
        }
        
        /// <summary>
        /// STEAM JOIN GAME FIX: Handle direct Steam lobby join requests
        /// </summary>
        private async void OnGameLobbyJoinRequested(Steamworks.Data.Lobby lobby, Steamworks.SteamId steamId)
        {
            if (debugLogging)
            {
                Debug.Log($"[MainMenu] Direct lobby join requested - Lobby: {lobby.Id}, From: {steamId}");
            }
            
            // Check if player is in active gameplay - don't interrupt their session
            if (IsPlayerInActiveGameplay())
            {
                Debug.Log("[MainMenu] Player is in active gameplay - ignoring direct lobby join request");
                return;
            }
            
            // Attempt to join the requested lobby directly
            if (steamLobby != null)
            {
                bool success = await steamLobby.JoinLobby(lobby.Id);
                
                if (success)
                {
                    Debug.Log($"[MainMenu] Successfully joined lobby {lobby.Id} via direct lobby join");
                }
                else
                {
                    Debug.LogError($"[MainMenu] Failed to join lobby {lobby.Id} via direct lobby join");
                }
            }
            else
            {
                Debug.LogError("[MainMenu] SimpleSteamLobby instance not available for direct lobby join");
            }
        }
        
        /// <summary>
        /// Check if player is currently in active gameplay that shouldn't be interrupted
        /// </summary>
        private bool IsPlayerInActiveGameplay()
        {
            // Check if we're in the gameplay scene and in an active game mode
            string currentScene = SceneManager.GetActiveScene().name;
            GameMode currentMode = GameManager.Instance.CurrentGameMode;
            
            bool inGameplayScene = currentScene == GameManager.GAMEPLAY_SCENE;
            bool inActiveGameMode = currentMode == GameMode.Singleplayer || 
                                   currentMode == GameMode.Host || 
                                   currentMode == GameMode.Client;
            
            bool isInActiveGameplay = inGameplayScene && inActiveGameMode;
            
            if (debugLogging && isInActiveGameplay)
            {
                Debug.Log($"[MainMenu] Player in active gameplay - Scene: {currentScene}, Mode: {currentMode}");
            }
            
            return isInActiveGameplay;
        }
        
        /// <summary>
        /// Process connect string from Rich Presence join requests
        /// </summary>
        private async Task ProcessConnectString(string connectString)
        {
            if (string.IsNullOrEmpty(connectString))
            {
                Debug.LogWarning("[MainMenu] Empty connect string received from Rich Presence join");
                return;
            }
            
            // Parse lobby parameter format: "+lobby 123456789"
            if (connectString.Contains("+lobby"))
            {
                string[] parts = connectString.Split(' ');
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    if (parts[i] == "+lobby" && ulong.TryParse(parts[i + 1], out ulong lobbyId))
                    {
                        Debug.Log($"[MainMenu] Processing Rich Presence join for lobby: {lobbyId}");
                        
                        // Auto-join the lobby
                        if (steamLobby != null)
                        {
                            Steamworks.SteamId steamLobbyId = new Steamworks.SteamId() { Value = lobbyId };
                            bool success = await steamLobby.JoinLobby(steamLobbyId);
                            
                            if (success)
                            {
                                Debug.Log($"[MainMenu] Successfully joined lobby {lobbyId} via Rich Presence");
                            }
                            else
                            {
                                Debug.LogError($"[MainMenu] Failed to join lobby {lobbyId} via Rich Presence");
                            }
                        }
                        else
                        {
                            Debug.LogError("[MainMenu] SimpleSteamLobby instance not available for Rich Presence join");
                        }
                        break;
                    }
                }
            }
            else
            {
                Debug.LogWarning($"[MainMenu] Unsupported connect string format: {connectString}");
            }
        }
        
        #region Button Handlers
        
        private void OnPlayClicked()
        {
            ShowPanel(gameModePanel);
        }
        
        private void OnSettingsClicked()
        {
            if (settingsUIController != null)
            {
                settingsUIController.OpenSettings(SettingsContext.MainMenu);
            }
            else
            {
                var settingsController = FindFirstObjectByType<SettingsUIController>();
                if (settingsController != null)
                {
                    settingsController.OpenSettings(SettingsContext.MainMenu);
                }
                else
                {
                    Debug.LogError("[MainMenu] Settings UI Controller not found!");
                }
            }
        }
        
        private void OnQuitClicked()
        {
            Application.Quit();
        }
        
        private void OnSoloClicked()
        {
            if (debugLogging) Debug.Log("[MainMenu] Solo selected - starting singleplayer");
            
            if (networkManager != null)
            {
                networkManager.StartSingleplayer();
                GameManager.Instance.LoadGameplayScene();
            }
            else
            {
                Debug.LogError("[MainMenu] CustomNetworkManager not found!");
            }
        }
        
        private void OnCoopClicked()
        {
            Debug.Log("[MainMenu] Opening multiplayer options");
            ShowPanel(multiplayerOptionsPanel);
        }
        
        private async void OnHostClicked()
        {
            if (debugLogging) Debug.Log("[MainMenu] Host selected - creating lobby");
            
            if (!SteamManager.Initialized)
            {
                Debug.LogError("[MainMenu] Steam not initialized - cannot create lobby");
                return;
            }
            
            if (steamLobby != null)
            {
                bool success = await steamLobby.CreateLobby("Wardbreaker Lobby");
                if (!success)
                {
                    Debug.LogError("[MainMenu] Failed to create lobby");
                }
                // UI will update automatically via lobby events
            }
        }
        
        private void OnJoinClicked()
        {
            if (debugLogging) Debug.Log("[MainMenu] Join selected - showing join lobby popup");
            
            if (!SteamManager.Initialized)
            {
                Debug.LogError("[MainMenu] Steam not initialized - cannot join lobby");
                return;
            }
            
            // Show the join lobby popup instead of navigating away
            ShowJoinLobbyPopup();
        }
        
        private async void OnConfirmJoinClicked()
        {
            if (lobbyIdInputField == null || string.IsNullOrEmpty(lobbyIdInputField.text))
            {
                Debug.LogError("[MainMenu] Please enter a valid lobby ID");
                return;
            }
            
            string lobbyIdString = lobbyIdInputField.text.Trim();
            
            if (!ulong.TryParse(lobbyIdString, out ulong lobbyIdValue))
            {
                Debug.LogError("[MainMenu] Invalid lobby ID format");
                return;
            }
            
            if (debugLogging) Debug.Log($"[MainMenu] Attempting to join lobby: {lobbyIdValue}");
            
            // Hide the popup
            HideJoinLobbyPopup();
            
            // Join lobby using existing SimpleSteamLobby functionality
            if (steamLobby != null)
            {
                Steamworks.SteamId steamLobbyId = new Steamworks.SteamId() { Value = lobbyIdValue };
                bool success = await steamLobby.JoinLobby(steamLobbyId);
                
                if (!success)
                {
                    Debug.LogError("[MainMenu] Failed to join lobby");
                    // Could show error popup here
                }
                // UI will update automatically via lobby events
            }
        }
        
        private void OnCancelJoinClicked()
        {
            if (debugLogging) Debug.Log("[MainMenu] Join cancelled");
            HideJoinLobbyPopup();
        }
        
        private void OnCopyLobbyIdClicked()
        {
            if (steamLobby != null && steamLobby.CurrentLobby.HasValue)
            {
                string lobbyId = steamLobby.CurrentLobby.Value.Id.ToString();
                GUIUtility.systemCopyBuffer = lobbyId;
                
                if (debugLogging) Debug.Log($"[MainMenu] Copied lobby ID to clipboard: {lobbyId}");
            }
        }
        
        private void OnInviteFriendsClicked()
        {
            if (!SteamManager.Initialized)
            {
                Debug.LogError("[MainMenu] Steam not initialized - cannot invite friends");
                return;
            }
            
            if (steamLobby == null || !steamLobby.IsInLobby)
            {
                Debug.LogError("[MainMenu] Not in a lobby - cannot invite friends");
                return;
            }
            
            if (debugLogging) Debug.Log("[MainMenu] Opening Steam overlay for friend invitations");
            
            if (Steamworks.SteamUtils.IsOverlayEnabled)
            {
                Steamworks.SteamFriends.OpenOverlay("friends");
            }
            else
            {
                Debug.LogWarning("[MainMenu] Steam overlay is disabled - cannot invite friends");
            }
        }
        
        private void OnStartGameClicked()
        {
            if (debugLogging) Debug.Log("[MainMenu] Start game clicked");
            
            if (steamLobby != null && steamLobby.IsLobbyOwner)
            {
                steamLobby.RequestStartGame();
            }
            else
            {
                Debug.LogWarning("[MainMenu] Only lobby owner can start the game");
            }
        }
        
        private void OnLeaveLobbyClicked()
        {
            if (debugLogging) Debug.Log("[MainMenu] Leave lobby clicked");
            
            if (steamLobby != null)
            {
                steamLobby.LeaveLobby();
            }
            
            if (networkManager != null)
            {
                networkManager.StopNetworking();
            }
        }
        
        #endregion
        
        #region Lobby Event Handlers
        
        private void OnLobbyCreated(Lobby lobby)
        {
            if (debugLogging) Debug.Log($"[MainMenu] Lobby created: {lobby.Id}");
            UpdateLobbyUI();
        }
        
        private void OnLobbyJoined(Lobby lobby)
        {
            if (debugLogging) Debug.Log($"[MainMenu] Joined lobby: {lobby.Id}");
            UpdateLobbyUI();
            
            // Auto-connect to host as client
            if (networkManager != null && !steamLobby.IsLobbyOwner)
            {
                networkManager.StartMultiplayerClient(lobby.Owner.Id);
            }
        }
        
        private void OnLobbyLeft()
        {
            if (debugLogging) Debug.Log("[MainMenu] Left lobby");
            ClearSteamRichPresence(); // Clear rich presence when leaving lobby
            UpdateLobbyUI();
            
            // Return to multiplayer options panel after leaving lobby
            ShowPanel(multiplayerOptionsPanel);
        }
        
        private void OnPlayerJoinedLobby(Friend friend)
        {
            if (debugLogging) Debug.Log($"[MainMenu] Player joined: {friend.Name}");
            UpdateLobbyUI();
        }
        
        private void OnPlayerLeftLobby(Friend friend)
        {
            if (debugLogging) Debug.Log($"[MainMenu] Player left: {friend.Name}");
            UpdateLobbyUI();
        }
        
        /// <summary>
        /// ISSUE FIX 5: Handle game start for clients - ensures clients follow host
        /// </summary>
        private void OnGameStartRequested()
        {
            if (debugLogging) Debug.Log("[MainMenu] Game start requested - transitioning to game");
            
            // Clear rich presence when game starts
            ClearSteamRichPresence();
            
            // If we're a client, the CustomNetworkManager will handle network connection
            // We just need to transition to gameplay scene
            if (!steamLobby.IsLobbyOwner)
            {
                if (debugLogging) Debug.Log("[MainMenu] Client following host to game scene");
                GameManager.Instance.LoadGameplayScene();
            }
        }
        
        #endregion
        
        private void OnDestroy()
        {
            // Clean up lobby event callbacks
            if (steamLobby != null)
            {
                steamLobby.OnLobbyCreated -= OnLobbyCreated;
                steamLobby.OnLobbyJoined -= OnLobbyJoined;
                steamLobby.OnLobbyLeft -= OnLobbyLeft;
                steamLobby.OnPlayerJoinedLobby -= OnPlayerJoinedLobby;
                steamLobby.OnPlayerLeftLobby -= OnPlayerLeftLobby;
                steamLobby.OnGameStartRequested -= OnGameStartRequested;
            }
            
            // Clean up Steam callbacks
            if (SteamManager.Initialized)
            {
                Steamworks.SteamFriends.OnGameRichPresenceJoinRequested -= OnGameRichPresenceJoinRequested;
                Steamworks.SteamFriends.OnGameLobbyJoinRequested -= OnGameLobbyJoinRequested;
                
                if (debugLogging)
                {
                    Debug.Log("[MainMenu] Steam callbacks unregistered");
                }
            }
        }
    }
    
    /// <summary>
    /// Represents a single player row in the lobby UI
    /// </summary>
    [System.Serializable]
    public class PlayerLobbyRow
    {
        [Header("Player Row Components")]
        public GameObject rowGameObject;
        public UnityEngine.UI.RawImage steamProfilePicture;
        public TMPro.TextMeshProUGUI playerNameText;
        public TMPro.TextMeshProUGUI hostIndicator;
        
        [Header("Default States")]
        public string defaultPlayerName = "Player 1";
        
        public void SetPlayer(Steamworks.Friend friend, bool isHost, Texture2D profileTexture = null)
        {
            if (rowGameObject != null) rowGameObject.SetActive(true);
            
            if (playerNameText != null) playerNameText.text = friend.Name;
            
            if (hostIndicator != null) 
            {
                hostIndicator.text = isHost ? "(Host)" : "";
                hostIndicator.gameObject.SetActive(isHost);
            }
            
            if (steamProfilePicture != null && profileTexture != null)
            {
                steamProfilePicture.texture = profileTexture;
                steamProfilePicture.gameObject.SetActive(true);
            }
        }
        
        /// <summary>
        /// ISSUE FIX 2: Set player with async Steam profile picture loading
        /// </summary>
        public async void SetPlayerWithProfilePicture(Steamworks.Friend friend, bool isHost, MonoBehaviour context)
        {
            if (rowGameObject != null) rowGameObject.SetActive(true);
            
            if (playerNameText != null) playerNameText.text = friend.Name;
            
            if (hostIndicator != null) 
            {
                hostIndicator.text = isHost ? "(Host)" : "";
                hostIndicator.gameObject.SetActive(isHost);
            }
            
            // ISSUE FIX 2: Load Steam profile picture asynchronously
            if (steamProfilePicture != null)
            {
                try
                {
                    var avatarImage = await friend.GetLargeAvatarAsync();
                    
                    // Ensure we're still valid after await (object might be destroyed)
                    if (steamProfilePicture != null && avatarImage != null && context != null)
                    {
                        // Convert Steamworks Image to Unity Texture2D
                        Texture2D avatarTexture = new Texture2D((int)avatarImage.Value.Width, (int)avatarImage.Value.Height, TextureFormat.RGBA32, false);
                        
                        // Get RGBA data from Steam image
                        var imageData = avatarImage.Value.Data;
                        UnityEngine.Color32[] colors = new UnityEngine.Color32[imageData.Length / 4];
                        
                        for (int i = 0; i < colors.Length; i++)
                        {
                            int pixelIndex = i * 4;
                            colors[i] = new UnityEngine.Color32(
                                imageData[pixelIndex + 2], // B -> R
                                imageData[pixelIndex + 1], // G -> G  
                                imageData[pixelIndex + 0], // R -> B
                                imageData[pixelIndex + 3]  // A -> A
                            );
                        }
                        
                        avatarTexture.SetPixels32(colors);
                        avatarTexture.Apply();
                        
                        steamProfilePicture.texture = avatarTexture;
                        steamProfilePicture.gameObject.SetActive(true);
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[PlayerLobbyRow] Failed to load avatar for {friend.Name}: {e.Message}");
                    // Hide profile picture on error
                    if (steamProfilePicture != null) steamProfilePicture.gameObject.SetActive(false);
                }
            }
        }
        
        public void SetDefault(int playerNumber)
        {
            if (rowGameObject != null) rowGameObject.SetActive(true);
            
            if (playerNameText != null) playerNameText.text = $"Player {playerNumber}";
            
            if (hostIndicator != null) hostIndicator.gameObject.SetActive(false);
            
            if (steamProfilePicture != null) steamProfilePicture.gameObject.SetActive(false);
        }
        
        public void Hide()
        {
            if (rowGameObject != null) rowGameObject.SetActive(false);
        }
    }
}