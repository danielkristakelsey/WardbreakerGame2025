using UnityEngine;
using UnityEngine.InputSystem;
using Mirror;
using Wardbreaker.Movement;
using Wardbreaker.Camera;
using WardbreakerGame.Networking;
using System;

namespace Wardbreaker.Input
{
    /// <summary>
    /// Mirror-compatible player input controller using Unity's New Input System
    /// Supports both MOBA (right-click to move) and WASD control schemes
    /// Uses Mirror Commands for multiplayer input handling
    /// </summary>
    [RequireComponent(typeof(NetworkIdentity))]
    public class PlayerInputController : NetworkBehaviour
    {
        [Header("Control Scheme Settings")]
        [SerializeField] private ControlScheme currentControlScheme = ControlScheme.MOBA;
        [SerializeField] private bool allowControlSchemeToggle = true;
        [SerializeField] private LayerMask groundLayer = 1; // Ground layer for click detection
        
        [Header("Input Sensitivity")]
        [SerializeField] private float mouseSensitivity = 2f;
        [SerializeField] private float wasdMovementSpeed = 5f;
        
        [Header("Debug")]
        [SerializeField] private bool debugInput = true;
        
        // Input Actions
        private WardBreakerInputActions inputActions;
        private UnityEngine.Camera playerCamera;
        
        // Input state
        private Vector2 currentMoveInput;
        private Vector2 currentMousePosition;
        private bool isMouseOverUI;
        
        // Component references
        private MovementController movementController;
        private TopDownCameraController cameraController;
        
        // Network state
        private uint nextSequenceId = 1;
        
        // Events
        public event Action OnCameraCenterRequested;
        public event Action<ControlScheme> OnControlSchemeChanged;
        
        public ControlScheme CurrentControlScheme => currentControlScheme;
        public bool IsMouseOverUI => isMouseOverUI;
        
        private void Awake()
        {
            // Get components
            movementController = GetComponent<MovementController>();
            cameraController = FindFirstObjectByType<TopDownCameraController>();
            
            // Find camera (will be created by camera system)
            playerCamera = UnityEngine.Camera.main;
            if (playerCamera == null)
            {
                playerCamera = FindFirstObjectByType<UnityEngine.Camera>();
            }
        }
        
        public override void OnStartLocalPlayer()
        {
            // Only enable input for local player
            if (!isLocalPlayer) return;
            
            // Initialize input actions
            inputActions = new WardBreakerInputActions();
            inputActions.Enable();
            SetupInputCallbacks();
            
            if (debugInput)
            {
                Debug.Log($"[PlayerInputController] Input enabled for local player {netId}");
            }
        }
        
        public override void OnStopLocalPlayer()
        {
            if (inputActions != null)
            {
                inputActions.Disable();
                inputActions.Dispose();
                inputActions = null;
            }
        }
        
        private void SetupInputCallbacks()
        {
            if (inputActions == null) return;
            
            // Movement inputs
            inputActions.Gameplay.MoveClick.performed += OnMoveClickPerformed;
            inputActions.Gameplay.MoveWASD.performed += OnMoveWASDPerformed;
            inputActions.Gameplay.MoveWASD.canceled += OnMoveWASDCanceled;
            
            // Mouse position tracking
            inputActions.Gameplay.MousePosition.performed += OnMousePositionChanged;
            
            // Interaction inputs
            inputActions.Gameplay.Interact.performed += OnInteractPerformed;
            inputActions.Gameplay.BasicAttack.performed += OnBasicAttackPerformed;
            
            // Ability inputs
            inputActions.Gameplay.AbilityQ.performed += ctx => OnAbilityPerformed(InteractionType.AbilityQ);
            inputActions.Gameplay.AbilityW.performed += ctx => OnAbilityPerformed(InteractionType.AbilityW);
            inputActions.Gameplay.AbilityE.performed += ctx => OnAbilityPerformed(InteractionType.AbilityE);
            inputActions.Gameplay.AbilityR.performed += ctx => OnAbilityPerformed(InteractionType.AbilityR);
            inputActions.Gameplay.AbilityShift.performed += ctx => OnAbilityPerformed(InteractionType.AbilityShift);
            
            // Camera controls
            inputActions.Gameplay.CameraCenter.performed += OnCameraCenterPerformed;
            
            // Control scheme toggle
            inputActions.Gameplay.ToggleControlScheme.performed += OnToggleControlScheme;
            
            if (debugInput)
            {
                Debug.Log($"[PlayerInputController] Input callbacks set up for control scheme: {currentControlScheme}");
            }
        }
        
        private void Update()
        {
            if (!isLocalPlayer) return;
            
            // Handle continuous WASD movement for WASD control scheme
            if (currentControlScheme == ControlScheme.WASD && currentMoveInput.magnitude > 0.1f)
            {
                HandleWASDMovement();
            }
            
            // Update mouse over UI detection
            UpdateMouseOverUI();
        }
        
        private void OnMoveClickPerformed(InputAction.CallbackContext context)
        {
            if (!isLocalPlayer) return;
            if (currentControlScheme != ControlScheme.MOBA) return;
            if (isMouseOverUI) return;
            
            Vector3 targetPosition = GetMouseWorldPosition();
            if (targetPosition != Vector3.zero)
            {
                // Client-side prediction: Move locally for immediate feedback
                if (movementController != null)
                {
                    movementController.MoveTo(targetPosition);
                }
                
                // Send to server for authority validation
                CmdMoveToPosition(targetPosition);
                
                if (debugInput)
                {
                    Debug.Log($"[PlayerInputController] Click-to-move requested to: {targetPosition}");
                }
            }
        }
        
        private void OnMoveWASDPerformed(InputAction.CallbackContext context)
        {
            if (!isLocalPlayer) return;
            if (currentControlScheme != ControlScheme.WASD) return;
            
            currentMoveInput = context.ReadValue<Vector2>();
        }
        
        private void OnMoveWASDCanceled(InputAction.CallbackContext context)
        {
            if (!isLocalPlayer) return;
            
            currentMoveInput = Vector2.zero;
            
            // Send stop command
            if (currentControlScheme == ControlScheme.WASD)
            {
                CmdStopMovement();
            }
        }
        
        private void HandleWASDMovement()
        {
            if (!isLocalPlayer) return;
            
            // Calculate movement direction
            Vector3 moveDirection = new Vector3(currentMoveInput.x, 0, currentMoveInput.y).normalized;
            
            // Apply camera-relative movement
            if (playerCamera != null)
            {
                Vector3 cameraForward = playerCamera.transform.forward;
                Vector3 cameraRight = playerCamera.transform.right;
                
                // Remove y component for top-down camera
                cameraForward.y = 0;
                cameraRight.y = 0;
                cameraForward.Normalize();
                cameraRight.Normalize();
                
                moveDirection = cameraForward * moveDirection.z + cameraRight * moveDirection.x;
            }
            
            // Client-side prediction: Apply movement locally for immediate feedback
            if (movementController != null)
            {
                movementController.SetWASDInput(moveDirection);
            }
            
            // Send to server at reduced frequency to avoid spam (client-side prediction)
            if (Time.fixedTime % 0.1f < Time.fixedDeltaTime) // ~10Hz for network efficiency
            {
                CmdMoveWithDirection(moveDirection);
            }
        }
        
        private void OnMousePositionChanged(InputAction.CallbackContext context)
        {
            if (!isLocalPlayer) return;
            currentMousePosition = context.ReadValue<Vector2>();
        }
        
        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (!isLocalPlayer) return;
            
            Vector3 interactPosition = GetMouseWorldPosition();
            if (interactPosition == Vector3.zero)
            {
                interactPosition = transform.position;
            }
            
            CmdInteract(interactPosition);
            
            if (debugInput)
            {
                Debug.Log($"[PlayerInputController] Interact requested at: {interactPosition}");
            }
        }
        
        private void OnBasicAttackPerformed(InputAction.CallbackContext context)
        {
            if (!isLocalPlayer) return;
            if (isMouseOverUI) return;
            
            Vector3 attackPosition = GetMouseWorldPosition();
            if (attackPosition != Vector3.zero)
            {
                CmdBasicAttack(attackPosition);
                
                if (debugInput)
                {
                    Debug.Log($"[PlayerInputController] Basic attack requested at: {attackPosition}");
                }
            }
        }
        
        private void OnAbilityPerformed(InteractionType abilityType)
        {
            if (!isLocalPlayer) return;
            
            Vector3 abilityPosition = GetMouseWorldPosition();
            if (abilityPosition == Vector3.zero)
            {
                abilityPosition = transform.position;
            }
            
            CmdUseAbility(abilityType, abilityPosition);
            
            if (debugInput)
            {
                Debug.Log($"[PlayerInputController] Ability {abilityType} requested at: {abilityPosition}");
            }
        }
        
        private void OnCameraCenterPerformed(InputAction.CallbackContext context)
        {
            if (!isLocalPlayer) return;
            
            // Camera centering is client-only
            OnCameraCenterRequested?.Invoke();
            
            if (debugInput)
            {
                Debug.Log("[PlayerInputController] Camera center requested");
            }
        }
        
        private void OnToggleControlScheme(InputAction.CallbackContext context)
        {
            if (!isLocalPlayer) return;
            if (!allowControlSchemeToggle) return;
            
            ControlScheme newScheme = currentControlScheme == ControlScheme.MOBA 
                ? ControlScheme.WASD 
                : ControlScheme.MOBA;
                
            SetControlScheme(newScheme);
        }
        
        private Vector3 GetMouseWorldPosition()
        {
            if (playerCamera == null) return Vector3.zero;
            
            Ray ray = playerCamera.ScreenPointToRay(currentMousePosition);
            
            if (Physics.Raycast(ray, out RaycastHit hit, Mathf.Infinity, groundLayer))
            {
                return hit.point;
            }
            
            // Fallback to plane intersection at y=0
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            if (groundPlane.Raycast(ray, out float distance))
            {
                return ray.GetPoint(distance);
            }
            
            return Vector3.zero;
        }
        
        private void UpdateMouseOverUI()
        {
            // Simple UI detection - can be expanded with EventSystem checks
            isMouseOverUI = UnityEngine.EventSystems.EventSystem.current != null && 
                          UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
        }
        
        
        
        
        
        /// <summary>
        /// Set the current control scheme
        /// </summary>
        public void SetControlScheme(ControlScheme scheme)
        {
            if (currentControlScheme == scheme) return;
            
            ControlScheme oldScheme = currentControlScheme;
            currentControlScheme = scheme;
            
            // Clear current input state
            currentMoveInput = Vector2.zero;
            
            // Update input action map bindings based on scheme
            UpdateInputActionsForScheme();
            
            OnControlSchemeChanged?.Invoke(currentControlScheme);
            
            if (debugInput)
            {
                Debug.Log($"[PlayerInputController] Control scheme changed: {oldScheme} -> {currentControlScheme}");
            }
        }
        
        private void UpdateInputActionsForScheme()
        {
            // Enable/disable specific bindings based on control scheme
            switch (currentControlScheme)
            {
                case ControlScheme.MOBA:
                    // Enable right-click move, disable WASD move
                    inputActions.Gameplay.MoveClick.Enable();
                    break;
                    
                case ControlScheme.WASD:
                    // Enable WASD move, right-click still works for basic attacks
                    inputActions.Gameplay.MoveWASD.Enable();
                    break;
            }
        }
        
        // Network Commands (Client to Server)
        [Command]
        private void CmdMoveToPosition(Vector3 destination)
        {
            // Server validates and applies movement
            if (movementController != null)
            {
                movementController.MoveTo(destination);
            }
            
            // NetworkTransform automatically syncs position to clients
        }
        
        [Command]
        private void CmdMoveWithDirection(Vector3 direction)
        {
            // Server calculates new position based on direction
            if (movementController != null)
            {
                Vector3 newPosition = transform.position + direction * wasdMovementSpeed * Time.fixedDeltaTime;
                movementController.SetWASDInput(direction);
            }
        }
        
        [Command]
        private void CmdStopMovement()
        {
            if (movementController != null)
            {
                movementController.Stop();
            }
        }
        
        [Command]
        private void CmdInteract(Vector3 position)
        {
            // Server handles interaction
            RpcInteractFeedback(position);
        }
        
        [Command]
        private void CmdBasicAttack(Vector3 position)
        {
            // Server handles basic attack
            RpcBasicAttackFeedback(position);
        }
        
        [Command]
        private void CmdUseAbility(InteractionType abilityType, Vector3 position)
        {
            // Server handles ability use
            RpcAbilityFeedback(abilityType, position);
        }
        
        // Network RPCs (Server to All Clients)
        [ClientRpc]
        private void RpcInteractFeedback(Vector3 position)
        {
            Debug.Log($"[All Clients] {netId} interacted at {position}");
            // Add visual/audio feedback here
        }
        
        [ClientRpc]
        private void RpcBasicAttackFeedback(Vector3 position)
        {
            Debug.Log($"[All Clients] {netId} basic attacked at {position}");
            // Add attack effects here
        }
        
        [ClientRpc]
        private void RpcAbilityFeedback(InteractionType abilityType, Vector3 position)
        {
            Debug.Log($"[All Clients] {netId} used {abilityType} at {position}");
            // Add ability effects here
        }
        
        private void OnDestroy()
        {
            inputActions?.Dispose();
        }
    }
}