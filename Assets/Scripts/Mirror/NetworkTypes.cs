using UnityEngine;
using Mirror;

namespace WardbreakerGame.Networking
{
    /// <summary>
    /// Types of movement for the input system
    /// </summary>
    public enum MovementType
    {
        Stop,           // Stop all movement
        ClickToMove,    // MOBA-style click to move
        WASDMove,       // Direct WASD movement
        Follow,         // Follow a target
        Forced          // Forced movement (knockback, teleport, etc.)
    }
    
    /// <summary>
    /// Types of player interactions
    /// </summary>
    public enum InteractionType
    {
        Interact,       // F key interaction
        BasicAttack,    // Left-click attack
        AbilityQ,       // Q ability
        AbilityW,       // W ability
        AbilityE,       // E ability
        AbilityR,       // R ability (ultimate)
        AbilityShift    // Shift ability (movement/utility)
    }
    
    /// <summary>
    /// Control schemes for input handling
    /// </summary>
    public enum ControlScheme
    {
        MOBA,  // Right-click to move (primary)
        WASD   // WASD movement (alternative)
    }
    
    /// <summary>
    /// Movement command structure for network communication
    /// </summary>
    [System.Serializable]
    public struct MovementCommand : NetworkMessage
    {
        public uint playerId;
        public Vector3 inputVector;     // For WASD input
        public Vector3 targetPosition;  // For click-to-move
        public MovementType movementType;
        public uint sequenceId;
        public float timestamp;
        
        public MovementCommand(uint id, Vector3 input, Vector3 target, MovementType type, uint sequence)
        {
            playerId = id;
            inputVector = input;
            targetPosition = target;
            movementType = type;
            sequenceId = sequence;
            timestamp = Time.time;
        }
    }
    
    /// <summary>
    /// Position synchronization structure for network communication
    /// </summary>
    [System.Serializable]
    public struct PositionSync : NetworkMessage
    {
        public uint playerId;
        public Vector3 position;
        public Vector3 velocity;
        public Quaternion rotation;
        public uint sequenceId;
        public float timestamp;
        
        public PositionSync(uint id, Vector3 pos, Vector3 vel, Quaternion rot, uint sequence)
        {
            playerId = id;
            position = pos;
            velocity = vel;
            rotation = rot;
            sequenceId = sequence;
            timestamp = Time.time;
        }
    }
    
    /// <summary>
    /// Interaction command structure for network communication
    /// </summary>
    [System.Serializable]
    public struct InteractionCommand : NetworkMessage
    {
        public uint playerId;
        public Vector3 position;
        public Vector3 direction;
        public InteractionType interactionType;
        public uint targetId; // For targeted abilities
        public float timestamp;
        
        public InteractionCommand(uint id, Vector3 pos, Vector3 dir, InteractionType type, uint target = 0)
        {
            playerId = id;
            position = pos;
            direction = dir;
            interactionType = type;
            targetId = target;
            timestamp = Time.time;
        }
    }
}