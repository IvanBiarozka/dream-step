namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>One resolved sword hit. A blocked hit is still an event so the swing counts as landed.</summary>
    public readonly struct DamageEvent
    {
        public readonly int AttackerId;
        public readonly int VictimId;
        public readonly ushort AttackId;
        public readonly int Amount;
        public readonly bool Blocked;

        public DamageEvent(int attackerId, int victimId, ushort attackId, int amount, bool blocked)
        {
            AttackerId = attackerId;
            VictimId = victimId;
            AttackId = attackId;
            Amount = amount;
            Blocked = blocked;
        }
    }
}
