using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>A shuriken that vanished this tick, where and why.</summary>
    public readonly struct ProjectileEnd
    {
        public readonly int OwnerId;
        public readonly ushort ThrowId;
        public readonly Vector3 Position;
        public readonly ProjectileEndReason Reason;

        public ProjectileEnd(in ProjectileState projectile, Vector3 position, ProjectileEndReason reason)
        {
            OwnerId = projectile.OwnerId;
            ThrowId = projectile.ThrowId;
            Position = position;
            Reason = reason;
        }
    }
}
