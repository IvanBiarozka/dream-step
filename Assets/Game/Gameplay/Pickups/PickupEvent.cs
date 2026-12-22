namespace DreamDuelArena.Gameplay.Pickups
{
    /// <summary>One item taken: from which point, by whom, and how much health or how many shurikens it gave.</summary>
    public readonly struct PickupEvent
    {
        public readonly int PickupIndex;
        public readonly int TakerId;
        public readonly PickupKind Kind;
        public readonly int Amount;

        public PickupEvent(int pickupIndex, int takerId, PickupKind kind, int amount)
        {
            PickupIndex = pickupIndex;
            TakerId = takerId;
            Kind = kind;
            Amount = amount;
        }
    }
}
