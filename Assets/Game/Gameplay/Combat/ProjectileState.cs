using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>A flying shuriken on the server. Owner and throw number name it for the clients.</summary>
    public readonly struct ProjectileState
    {
        public readonly int OwnerId;
        public readonly ushort ThrowId;
        public readonly Vector3 Position;
        public readonly Vector3 Direction;
        public readonly ushort TicksLeft;

        public ProjectileState(int ownerId, ushort throwId, Vector3 position, Vector3 direction, ushort ticksLeft)
        {
            OwnerId = ownerId;
            ThrowId = throwId;
            Position = position;
            Direction = direction;
            TicksLeft = ticksLeft;
        }

        public ProjectileState MovedTo(Vector3 position) =>
            new ProjectileState(OwnerId, ThrowId, position, Direction, (ushort)(TicksLeft - 1));
    }
}
