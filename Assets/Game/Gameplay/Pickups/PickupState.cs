using UnityEngine;

namespace DreamDuelArena.Gameplay.Pickups
{
    /// <summary>
    /// One item point on the map. A medkit point holds one medkit, a shuriken point holds several shurikens;
    /// Remaining falls as players take them and returns to Initial only on a new round. HealAmount is what a
    /// medkit of this point restores; it is set on the point itself and unused by shuriken points.
    /// </summary>
    public readonly struct PickupState
    {
        public readonly PickupKind Kind;
        public readonly Vector3 Position;
        public readonly int Initial;
        public readonly int Remaining;
        public readonly int HealAmount;

        public PickupState(PickupKind kind, Vector3 position, int initial, int remaining, int healAmount = 0)
        {
            Kind = kind;
            Position = position;
            Initial = initial;
            Remaining = remaining;
            HealAmount = healAmount;
        }

        public PickupState WithRemaining(int remaining) =>
            new PickupState(Kind, Position, Initial, remaining, HealAmount);
    }
}
