using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>What a sword needs to know about a target at one past tick: its capsule, facing and block.</summary>
    public readonly struct CombatPose
    {
        public readonly Vector3 Position;
        public readonly float Yaw;
        public readonly bool IsLow;
        public readonly bool IsBlocking;

        public CombatPose(Vector3 position, float yaw, bool isLow, bool isBlocking)
        {
            Position = position;
            Yaw = yaw;
            IsLow = isLow;
            IsBlocking = isBlocking;
        }
    }
}
