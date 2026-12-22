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
    }
}
