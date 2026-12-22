using System;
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

        /// <summary>Raised with the new health and the maximum whenever the health changes; the HUD listens.</summary>
        public event Action<int, int> HealthChanged;

        public int Id { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public bool IsAlive => Health > 0;

        public void Initialize(int id, MotorSettings settings)
        {
            Id = id;
            MaxHealth = settings.MaxHealth;
            hitAttackId = 0;
            ChangeHealth(MaxHealth);
        }

        public void ApplyDamage(int amount) => ChangeHealth(Mathf.Max(0, Health - amount));

        /// <summary>Health as the server published it; clients use this instead of ApplyDamage.</summary>
        public void SetHealth(int value) => ChangeHealth(Mathf.Clamp(value, 0, MaxHealth));

        /// <summary>True when this swing has already been resolved against an opponent.</summary>
        public bool HasHit(ushort attackId) => attackId != 0 && hitAttackId == attackId;

        public void RecordHit(ushort attackId) => hitAttackId = attackId;

        public Combatant ToCombatant(in PlayerMoveState move, in PlayerActionState actions) =>
            new Combatant(Id, move, actions, IsAlive, HasHit(actions.AttackId));

        private void ChangeHealth(int value)
        {
            bool changed = value != Health;
            Health = value;

            if (changed)
                HealthChanged?.Invoke(Health, MaxHealth);
        }
    }
}
