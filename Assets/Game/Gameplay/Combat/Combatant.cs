using DreamDuelArena.Gameplay.Player;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>Value copy of what melee resolution needs to know about a player at one tick.</summary>
    public readonly struct Combatant
    {
        public readonly int Id;
        public readonly Vector3 Position;
        public readonly float Yaw;
        public readonly float Pitch;
        public readonly bool IsLow;
        public readonly bool IsBlocking;
        public readonly AttackPhase AttackPhase;
        public readonly ushort AttackId;
        public readonly bool IsAlive;
        public readonly bool AlreadyHit;

        public Combatant(
            int id,
            in PlayerMoveState move,
            in PlayerActionState actions,
            bool isAlive,
            bool alreadyHit)
        {
            Id = id;
            Position = move.Position;
            Yaw = move.Yaw;
            Pitch = move.Pitch;
            IsLow = move.IsLow;
            IsBlocking = actions.IsBlocking;
            AttackPhase = actions.AttackPhase;
            AttackId = actions.AttackId;
            IsAlive = isAlive;
            AlreadyHit = alreadyHit;
        }

        private Combatant(in Combatant source, Vector3 position, float yaw, bool isLow, bool isBlocking)
        {
            Id = source.Id;
            Position = position;
            Yaw = yaw;
            Pitch = source.Pitch;
            IsLow = isLow;
            IsBlocking = isBlocking;
            AttackPhase = source.AttackPhase;
            AttackId = source.AttackId;
            IsAlive = source.IsAlive;
            AlreadyHit = source.AlreadyHit;
        }

        /// <summary>The same player placed somewhere else (a past pose for the lag policy); the rest is kept.</summary>
        public Combatant WithPose(Vector3 position, float yaw, bool isLow, bool isBlocking) =>
            new Combatant(this, position, yaw, isLow, isBlocking);

        public CombatPose ToPose() => new CombatPose(Position, Yaw, IsLow, IsBlocking);
    }
}
