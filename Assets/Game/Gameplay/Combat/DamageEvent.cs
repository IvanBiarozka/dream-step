namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>
    /// One resolved hit of a sword or a shuriken. A blocked hit is still an event so the swing counts as landed.
    /// AttackId is the swing number for a sword and the throw number for a shuriken.
    /// </summary>
    public readonly struct DamageEvent
    {
        public readonly int AttackerId;
        public readonly int VictimId;
        public readonly ushort AttackId;
        public readonly int Amount;
        public readonly bool Blocked;
        public readonly DamageKind Kind;

        public DamageEvent(
            int attackerId,
            int victimId,
            ushort attackId,
            int amount,
            bool blocked,
            DamageKind kind = DamageKind.Sword)
        {
            AttackerId = attackerId;
            VictimId = victimId;
            AttackId = attackId;
            Amount = amount;
            Blocked = blocked;
            Kind = kind;
        }
    }
}
