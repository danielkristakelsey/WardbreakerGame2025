using UnityEngine;
using UnityEngine.AI;
using Mirror;
using WardbreakerGame.Networking;
using System.Collections.Generic;
using System;

namespace Wardbreaker.Movement
{
    /// <summary>
    /// Mirror-compatible NavMesh-based movement controller
    /// Supports both MOBA (right-click to move) and WASD movement styles
    /// Provides visual movement indicators and server-authoritative movement
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(NetworkIdentity))]
    public class MovementController : NetworkBehaviour
    {
        [Header("Movement Settings")]
        [SerializeField] private float baseMovementSpeed = 5.0f;
        [SerializeField] private float acceleration = 12.0f;
        [SerializeField] private float deceleration = 16.0f;
        [SerializeField] private float rotationSpeed = 8.0f;
        [SerializeField] private float stoppingDistance = 0.1f;
        
        [Header("WASD Movement")]
        [SerializeField] private float wasdSpeedMultiplier = 1.2f;
        [SerializeField] private float wasdDamping = 0.9f;
        [SerializeField] private bool smoothWASDTransitions = true;
        
        [Header("Visual Indicators")]
        [SerializeField] private GameObject moveIndicatorPrefab;
        [SerializeField] private LineRenderer pathRenderer;
        [SerializeField] private bool showMovementPath = true;
        [SerializeField] private bool showDestinationIndicator = true;
        [SerializeField] private float indicatorDuration = 1.0f;
        
        [Header("Performance Optimization")]
        [SerializeField] private int maxPathNodes = 64;
        [SerializeField] private float pathUpdateInterval = 0.1f;
        [SerializeField] private bool usePathPooling = true;
        
        [Header("Debug")]
        [SerializeField] private bool debugMovement = true;
        [SerializeField] private bool debugPerformance = false;
        
        // Components
        private NavMeshAgent navAgent;
        
        // Movement state
        private Vector3 currentDestination;
        private MovementType currentMovementType = MovementType.Stop;
        private bool hasDestination = false;
        private bool isMoving = false;
        
        // WASD movement state
        private Vector3 wasdInputVector = Vector3.zero;
        private Vector3 wasdVelocity = Vector3.zero;
        private Vector3 wasdTargetVelocity = Vector3.zero;
        
        // Visual components
        private GameObject activeIndicator;
        private List<Vector3> currentPath = new List<Vector3>();
        
        // Path timing
        private float lastPathUpdateTime = 0f;
        
        // Network sync variables (server-authoritative)
        [SyncVar(hook = nameof(OnNetworkDestinationChanged))] private Vector3 networkDestination;
        [SyncVar(hook = nameof(OnNetworkMovementTypeChanged))] private MovementType networkMovementType;
        
        // Client-side prediction variables
        private Vector3 predictedDestination;
        private MovementType predictedMovementType;
        private float lastServerUpdateTime;
        
        // Object pooling
        private static Queue<Vector3[]> pathPool = new Queue<Vector3[]>();
        
        // Performance tracking
        private int frameCount = 0;
        private float performanceTimer = 0f;
        
        public event Action<Vector3> OnDestinationReached;
        public event Action<Vector3> OnMovementStarted;
        public event Action OnMovementStopped;
        
        // Public properties
        public bool IsMoving => isMoving;
        public Vector3 CurrentDestination => currentDestination;
        public float CurrentSpeed => navAgent != null ? navAgent.velocity.magnitude : 0f;
        public MovementType CurrentMovementType => currentMovementType;
        
        private void Awake()
        {
            navAgent = GetComponent<NavMeshAgent>();
            
            // Initialize NavMesh agent
            if (navAgent != null)
            {
                navAgent.speed = baseMovementSpeed;
                navAgent.acceleration = acceleration;
                navAgent.stoppingDistance = stoppingDistance;
                navAgent.angularSpeed = rotationSpeed * 100f;
            }
            
            SetupPathRenderer();
            
            // Initialize object pooling
            InitializePathPooling();
        }
        
        private void Start()
        {
            if (debugMovement)
            {
                Debug.Log($"[MovementController] Initialized - NetID: {netId}, HasAuthority: {hasAuthority}, NavAgent: {navAgent != null}");
            }
        }
        
        private void Update()
        {
            // Performance tracking
            if (debugPerformance)
            {
                TrackPerformance();
            }
            
            // Handle movement based on authority
            if (hasAuthority)
            {
                UpdateMovement();
            }
            else
            {
                // Remote players sync from network state
                UpdateNetworkMovement();
            }
            
            // Update visual indicators for all players
            UpdateVisuals();
        }
        
        private void UpdateMovement()
        {
            if (navAgent == null || !navAgent.isOnNavMesh) return;
            
            // Handle different movement types
            switch (currentMovementType)
            {
                case MovementType.ClickToMove:
                    UpdateClickToMove();
                    break;
                    
                case MovementType.WASDMove:
                    UpdateWASDMovement();
                    break;
                    
                case MovementType.Stop:
                    StopMovement();
                    break;
            }
            
            // Check if reached destination
            if (hasDestination && !navAgent.pathPending)
            {
                float remainingDistance = navAgent.remainingDistance;
                if (remainingDistance <= stoppingDistance)
                {
                    OnReachedDestination();
                }
            }
            
            // Update movement state
            isMoving = navAgent.velocity.magnitude > 0.1f;
        }
        
        private void UpdateClickToMove()
        {
            // NavAgent handles pathfinding automatically
            if (hasDestination && navAgent.destination != currentDestination)
            {
                navAgent.SetDestination(currentDestination);
            }
        }
        
        private void UpdateWASDMovement()
        {
            if (wasdInputVector.magnitude < 0.01f)
            {
                // No input, gradually stop
                navAgent.velocity = Vector3.Lerp(navAgent.velocity, Vector3.zero, Time.deltaTime * deceleration);
                return;
            }
            
            // Calculate target velocity based on input
            wasdTargetVelocity = wasdInputVector.normalized * baseMovementSpeed * wasdSpeedMultiplier;
            
            if (smoothWASDTransitions)
            {
                // Smooth acceleration
                wasdVelocity = Vector3.Lerp(wasdVelocity, wasdTargetVelocity, Time.deltaTime * acceleration);
            }
            else
            {
                wasdVelocity = wasdTargetVelocity;
            }
            
            // Apply movement
            if (navAgent.enabled && navAgent.isOnNavMesh)
            {
                navAgent.Move(wasdVelocity * Time.deltaTime);
                
                // Rotate towards movement direction
                if (wasdVelocity.magnitude > 0.1f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(wasdVelocity.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
                }
                
                // Apply damping
                wasdVelocity *= wasdDamping;
            }
        }
        
        /// <summary>
        /// Handle movement request - validates and applies movement
        /// </summary>
        public void HandleMovementRequest(Vector3 worldPosition, MovementType movementType)
        {
            // Validate movement request
            if (!hasAuthority)
            {
                if (debugMovement)
                {
                    Debug.LogWarning("[MovementController] Ignoring movement request - no authority");
                }
                return;
            }
            
            // Validate position
            if (!IsValidDestination(worldPosition))
            {
                if (debugMovement)
                {
                    Debug.LogWarning($"[MovementController] Invalid destination: {worldPosition}");
                }
                return;
            }
            
            // Apply movement locally
            ApplyMovement(worldPosition, movementType);
            
            if (debugMovement)
            {
                Debug.Log($"[MovementController] Movement requested to {worldPosition} (Type: {movementType})");
            }
        }
        
        /// <summary>
        /// Apply movement locally and sync to network
        /// </summary>
        private void ApplyMovement(Vector3 worldPosition, MovementType movementType)
        {
            // Update movement state
            currentDestination = worldPosition;
            currentMovementType = movementType;
            hasDestination = true;
            
            // Sync to network
            networkDestination = worldPosition;
            networkMovementType = movementType;
            
            // Clear WASD input when switching to click-to-move
            if (movementType == MovementType.ClickToMove)
            {
                wasdInputVector = Vector3.zero;
                wasdVelocity = Vector3.zero;
            }
            
            // Set NavMesh destination for click-to-move
            if (movementType == MovementType.ClickToMove && navAgent != null && navAgent.isOnNavMesh)
            {
                navAgent.SetDestination(worldPosition);
                OnMovementStarted?.Invoke(worldPosition);
            }
            
            // Show visual indicator
            if (showDestinationIndicator && movementType == MovementType.ClickToMove)
            {
                ShowDestinationIndicator(worldPosition);
            }
        }
        
        /// <summary>
        /// Update movement for remote players based on network state
        /// </summary>
        private void UpdateNetworkMovement()
        {
            // For remote players, smoothly interpolate to server position
            if (networkMovementType == MovementType.ClickToMove && navAgent != null && navAgent.isOnNavMesh)
            {
                if (Vector3.Distance(transform.position, networkDestination) > 0.1f)
                {
                    navAgent.SetDestination(networkDestination);
                }
            }
        }
        
        /// <summary>
        /// SyncVar hook for network destination changes
        /// </summary>
        private void OnNetworkDestinationChanged(Vector3 oldValue, Vector3 newValue)
        {
            if (!hasAuthority && networkMovementType == MovementType.ClickToMove)
            {
                // Server correction - adjust prediction
                currentDestination = newValue;
                if (navAgent != null && navAgent.isOnNavMesh)
                {
                    navAgent.SetDestination(newValue);
                }
                
                if (debugMovement)
                {
                    Debug.Log($"[MovementController] Server correction: destination {newValue}");
                }
            }
        }
        
        /// <summary>
        /// SyncVar hook for network movement type changes
        /// </summary>
        private void OnNetworkMovementTypeChanged(MovementType oldValue, MovementType newValue)
        {
            if (!hasAuthority)
            {
                currentMovementType = newValue;
                
                if (debugMovement)
                {
                    Debug.Log($"[MovementController] Server correction: movement type {newValue}");
                }
            }
        }
        
        private bool IsValidDestination(Vector3 position)
        {
            // Check if position is on NavMesh
            NavMeshHit hit;
            return NavMesh.SamplePosition(position, out hit, 2.0f, NavMesh.AllAreas);
        }
        
        private void OnReachedDestination()
        {
            hasDestination = false;
            currentMovementType = MovementType.Stop;
            
            OnDestinationReached?.Invoke(currentDestination);
            HideDestinationIndicator();
            
            if (debugMovement)
            {
                Debug.Log($"[MovementController] Reached destination: {currentDestination}");
            }
        }
        
        
        private void UpdateVisuals()
        {
            // Update path visualization
            if (showMovementPath && pathRenderer != null && Time.time - lastPathUpdateTime > pathUpdateInterval)
            {
                UpdatePathVisualization();
                lastPathUpdateTime = Time.time;
            }
            
            // Update destination indicator
            if (activeIndicator != null)
            {
                // Add any indicator animations here
            }
        }
        
        private void UpdatePathVisualization()
        {
            if (!isMoving || navAgent == null || !navAgent.hasPath) 
            {
                if (pathRenderer != null)
                {
                    pathRenderer.positionCount = 0;
                }
                return;
            }
            
            // Get path corners
            NavMeshPath path = navAgent.path;
            Vector3[] corners = path.corners;
            
            if (corners.Length > 1)
            {
                // Limit path nodes for performance
                int nodeCount = Mathf.Min(corners.Length, maxPathNodes);
                
                // Update line renderer
                pathRenderer.positionCount = nodeCount;
                for (int i = 0; i < nodeCount; i++)
                {
                    pathRenderer.SetPosition(i, corners[i] + Vector3.up * 0.1f);
                }
            }
        }
        
        private void ShowDestinationIndicator(Vector3 position)
        {
            HideDestinationIndicator();
            
            if (moveIndicatorPrefab != null)
            {
                activeIndicator = Instantiate(moveIndicatorPrefab, position, Quaternion.identity);
                
                // Auto-destroy after duration
                if (indicatorDuration > 0)
                {
                    Destroy(activeIndicator, indicatorDuration);
                }
            }
        }
        
        private void HideDestinationIndicator()
        {
            if (activeIndicator != null)
            {
                Destroy(activeIndicator);
                activeIndicator = null;
            }
        }
        
        private void SetupPathRenderer()
        {
            if (pathRenderer != null)
            {
                pathRenderer.startWidth = 0.1f;
                pathRenderer.endWidth = 0.1f;
                pathRenderer.positionCount = 0;
                
                // Set material if not already set
                if (pathRenderer.material == null)
                {
                    pathRenderer.material = new Material(Shader.Find("Sprites/Default"));
                    pathRenderer.material.color = new Color(0.5f, 0.8f, 1.0f, 0.5f);
                }
            }
        }
        
        private void InitializePathPooling()
        {
            if (!usePathPooling) return;
            
            // Pre-allocate path arrays
            for (int i = 0; i < 10; i++)
            {
                pathPool.Enqueue(new Vector3[maxPathNodes]);
            }
        }
        
        private void TrackPerformance()
        {
            frameCount++;
            performanceTimer += Time.deltaTime;
            
            if (performanceTimer >= 1.0f)
            {
                float fps = frameCount / performanceTimer;
                Debug.Log($"[MovementController] Performance: {fps:F1} FPS, NavAgent Speed: {navAgent.velocity.magnitude:F2}");
                
                frameCount = 0;
                performanceTimer = 0f;
            }
        }
        
        private Vector3[] GetPooledPathArray()
        {
            if (pathPool.Count > 0)
            {
                return pathPool.Dequeue();
            }
            return new Vector3[maxPathNodes];
        }
        
        private void ReturnPathArrayToPool(Vector3[] array)
        {
            if (array != null && array.Length == maxPathNodes)
            {
                Array.Clear(array, 0, array.Length);
                pathPool.Enqueue(array);
            }
        }
        
        // Public API Methods
        
        /// <summary>
        /// Request movement to a world position
        /// </summary>
        public void MoveTo(Vector3 worldPosition)
        {
            HandleMovementRequest(worldPosition, MovementType.ClickToMove);
        }
        
        /// <summary>
        /// Set destination directly (for Mirror Commands)
        /// </summary>
        public void SetDestination(Vector3 destination)
        {
            HandleMovementRequest(destination, MovementType.ClickToMove);
        }
        
        /// <summary>
        /// Set WASD input direction
        /// </summary>
        public void SetWASDInput(Vector3 inputDirection)
        {
            if (!hasAuthority) return;
            
            wasdInputVector = inputDirection;
            currentMovementType = inputDirection.magnitude > 0.01f ? MovementType.WASDMove : MovementType.Stop;
            
            // Sync to network
            networkMovementType = currentMovementType;
        }
        
        /// <summary>
        /// Stop all movement immediately
        /// </summary>
        public void Stop()
        {
            currentMovementType = MovementType.Stop;
            networkMovementType = MovementType.Stop;
            StopMovement();
        }
        
        /// <summary>
        /// Stop movement (Mirror Commands compatibility)
        /// </summary>
        public void StopMovement()
        {
            if (navAgent != null && navAgent.isOnNavMesh)
            {
                navAgent.velocity = Vector3.zero;
                navAgent.isStopped = true;
                navAgent.isStopped = false; // Re-enable for future movement
            }
            
            wasdInputVector = Vector3.zero;
            wasdVelocity = Vector3.zero;
            hasDestination = false;
            isMoving = false;
            
            OnMovementStopped?.Invoke();
        }
        
        /// <summary>
        /// Get current velocity
        /// </summary>
        public Vector3 GetVelocity()
        {
            return navAgent != null ? navAgent.velocity : Vector3.zero;
        }
        
        /// <summary>
        /// Set velocity directly (used by prediction system)
        /// </summary>
        public void SetVelocity(Vector3 velocity)
        {
            if (navAgent != null && navAgent.isOnNavMesh)
            {
                navAgent.velocity = velocity;
            }
        }
        
        
        private void OnDestroy()
        {
            // Clean up visual indicators
            HideDestinationIndicator();
        }
        
        private void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || navAgent == null) return;
            
            // Draw destination
            if (hasDestination)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(currentDestination, 0.5f);
                Gizmos.DrawLine(transform.position, currentDestination);
            }
            
            // Draw velocity
            if (navAgent.velocity.magnitude > 0.1f)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawRay(transform.position, navAgent.velocity);
            }
        }
    }
}