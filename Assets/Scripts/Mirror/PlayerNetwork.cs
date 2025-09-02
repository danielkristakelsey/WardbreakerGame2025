using Mirror;
using UnityEngine;
using UnityEngine.InputSystem;
using Steamworks;
using TMPro;
using Wardbreaker.Input;
using Wardbreaker.Movement;

namespace WardbreakerGame.Networking
{
    [RequireComponent(typeof(NetworkIdentity))]
    public class PlayerNetwork : NetworkBehaviour
    {
        [Header("Player Info")]
        [SyncVar(hook = nameof(OnNameChanged))]
        public string playerName = "Player";
        
        [SyncVar(hook = nameof(OnPlayerIdChanged))]
        public uint playerId;
        
        [SyncVar]
        public ulong steamId;
        
        [Header("Components")]
        private PlayerInput playerInput;
        private PlayerInputController inputController;
        private MovementController movementController;
        private CharacterController characterController;
        private TextMeshPro nameDisplay;
        
        [Header("Visual")]
        [SerializeField] private MeshRenderer meshRenderer;
        private Color localPlayerColor = Color.green;
        private Color remotePlayerColor = Color.yellow;
        
        private void Awake()
        {
            // Get components
            playerInput = GetComponent<PlayerInput>();
            inputController = GetComponent<PlayerInputController>();
            movementController = GetComponent<MovementController>();
            characterController = GetComponent<CharacterController>();
            meshRenderer = GetComponentInChildren<MeshRenderer>();
            
            // Find or create name display
            nameDisplay = GetComponentInChildren<TextMeshPro>();
            if (nameDisplay == null)
            {
                GameObject nameObj = new GameObject("NameDisplay");
                nameObj.transform.SetParent(transform);
                nameObj.transform.localPosition = new Vector3(0, 2.5f, 0);
                nameDisplay = nameObj.AddComponent<TextMeshPro>();
                nameDisplay.text = playerName;
                nameDisplay.alignment = TextAlignmentOptions.Center;
                nameDisplay.fontSize = 4;
            }
        }
        
        public override void OnStartLocalPlayer()
        {
            Debug.Log("[PlayerNetwork] Starting local player");
            
            // Enable input for local player
            if (playerInput != null)
                playerInput.enabled = true;
            
            if (inputController != null)
                inputController.enabled = true;
            
            // Set local player color
            if (meshRenderer != null)
            {
                meshRenderer.material.color = localPlayerColor;
            }
            
            // Camera follow
            GameObject cameraController = GameObject.Find("CameraController");
            if (cameraController != null)
            {
                var follow = cameraController.GetComponent<CameraFollow>();
                if (follow == null)
                {
                    follow = cameraController.AddComponent<CameraFollow>();
                }
                follow.SetTarget(transform);
            }
            
            // Set player name from Steam
            if (SteamManager.Initialized)
            {
                string steamName = SteamFriends.GetPersonaName();
                ulong steamIdValue = SteamUser.GetSteamID().m_SteamID;
                CmdSetPlayerInfo(steamName, steamIdValue);
            }
            else
            {
                CmdSetPlayerInfo($"Player {netId}", 0);
            }
        }
        
        public override void OnStartClient()
        {
            Debug.Log($"[PlayerNetwork] Starting client for player {netId}");
            
            // Disable components for non-local players
            if (!isLocalPlayer)
            {
                if (playerInput != null)
                    playerInput.enabled = false;
                
                if (inputController != null)
                    inputController.enabled = false;
                
                // Remote players still need movement controller for position updates
                if (movementController != null)
                    movementController.enabled = true;
                
                // Set remote player color
                if (meshRenderer != null)
                {
                    meshRenderer.material.color = remotePlayerColor;
                }
            }
        }
        
        public override void OnStopClient()
        {
            Debug.Log($"[PlayerNetwork] Stopping client for player {netId}");
        }
        
        [Command]
        private void CmdSetPlayerInfo(string newName, ulong newSteamId)
        {
            playerName = newName;
            steamId = newSteamId;
            Debug.Log($"[Server] Player {netId} set name to: {newName}, Steam ID: {newSteamId}");
        }
        
        private void OnNameChanged(string oldName, string newName)
        {
            Debug.Log($"[PlayerNetwork] Name changed from {oldName} to {newName}");
            
            // Update name display
            if (nameDisplay != null)
            {
                nameDisplay.text = newName;
            }
            
            // Update any UI elements
            UpdatePlayerUI();
        }
        
        private void OnPlayerIdChanged(uint oldId, uint newId)
        {
            Debug.Log($"[PlayerNetwork] Player ID changed from {oldId} to {newId}");
        }
        
        private void UpdatePlayerUI()
        {
            // This will be expanded later for lobby UI updates
        }
        
        // Movement handling - called by PlayerInputController
        [Command]
        public void CmdMove(Vector3 destination)
        {
            // Server validates movement
            if (movementController != null)
            {
                movementController.SetDestination(destination);
                
                // Mirror's NetworkTransform will automatically sync position
            }
        }
        
        [Command]
        public void CmdSetMoving(bool isMoving)
        {
            RpcSetMoving(isMoving);
        }
        
        [ClientRpc]
        private void RpcSetMoving(bool isMoving)
        {
            // Update animation state on all clients
            if (movementController != null)
            {
                movementController.IsMoving = isMoving;
            }
        }
        
        // Interaction handling
        [Command]
        public void CmdInteract()
        {
            Debug.Log($"[Server] Player {playerName} interacted");
            RpcInteractFeedback();
        }
        
        [ClientRpc]
        private void RpcInteractFeedback()
        {
            Debug.Log($"[All Clients] {playerName} performed an interaction!");
            
            // Visual feedback could go here
            // For example: particle effect, sound, etc.
        }
        
        // Helper method to check if this is the local player
        public bool IsLocalPlayer => isLocalPlayer;
        
        // Helper method to check if we have authority
        public bool HasAuthority => hasAuthority;
    }
    
    // Simple camera follow component
    public class CameraFollow : MonoBehaviour
    {
        private Transform target;
        private Vector3 offset = new Vector3(0, 10, -10);
        private float smoothSpeed = 5f;
        
        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            
            // Set initial position
            if (target != null)
            {
                transform.position = target.position + offset;
                transform.LookAt(target);
            }
        }
        
        private void LateUpdate()
        {
            if (target != null)
            {
                Vector3 desiredPosition = target.position + offset;
                Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
                transform.position = smoothedPosition;
                
                transform.LookAt(target);
            }
        }
    }
}