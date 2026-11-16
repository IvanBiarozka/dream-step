using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Everything the motor needs to continue a simulation. Anything that changes movement lives here,
    /// so Capture/Restore replays are exact. Position is the point under the capsule (feet).
    /// </summary>
    public struct PlayerMoveState
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Yaw;

        // Degrees, positive looks up; aim of melee and projectiles depends on it.
        public float Pitch;

        public bool Grounded;
        public ushort CoyoteTicks;
        public ushort JumpBufferTicks;
    }
}
