using DreamDuelArena.Gameplay.Player;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>
    /// Health of one player and the record of the swing that already landed. Only the server changes it;
    /// clients mirror the health it publishes. It is not part of the replay snapshot: health is never predicted.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerCombatComponent : MonoBehaviour
    {
        private ushort hitAttackId;

        public int Id { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public bool IsAlive => Health > 0;

        public void Initialize(int id, MotorSettings settings)
        {
            Id = id;
            MaxHealth = settings.MaxHealth;
            Health = MaxHealth;
            hitAttackId = 0;
        }

        public void ApplyDamage(int amount) => Health = Mathf.Max(0, Health - amount);

        /// <summary>Health as the server published it; clients use this instead of ApplyDamage.</summary>
        public void SetHealth(int value) => Health = Mathf.Clamp(value, 0, MaxHealth);

        /// <summary>True when this swing has already been resolved against an opponent.</summary>
        public bool HasHit(ushort attackId) => attackId != 0 && hitAttackId == attackId;

        public void RecordHit(ushort attackId) => hitAttackId = attackId;

        public Combatant ToCombatant(in PlayerMoveState move, in PlayerActionState actions) =>
            new Combatant(Id, move, actions, IsAlive, HasHit(actions.AttackId));
    }
}
