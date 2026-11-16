using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Everything the motor needs to continue a simulation. Anything that changes movement lives here,
    /// so Capture/Restore replays are exact. Position is the point under the capsule (feet).
    /// There is deliberately no invulnerability flag: a dash never makes a player immune to damage.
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

        // Slide: the capsule stays low (IsLow) until the standing capsule fits again.
        public bool IsLow;
        public ushort SlideTicksLeft;
        public ushort SlideCooldownTicks;

        // Dash: one charge; the recharge timer starts when the dash ends.
        public Vector3 DashDirection;
        public ushort DashTicksLeft;
        public ushort DashCooldownTicks;

        // Wall run: lockout blocks re-entry after a bounce until the player has left the wall.
        public bool IsWallRunning;
        public bool IsWallLockout;
        public Vector3 WallNormal;

        // Fixed at entry: the speed the player had when it touched the wall, at least WallRunMinSpeed.
        public float WallRunSpeed;
    }
}
