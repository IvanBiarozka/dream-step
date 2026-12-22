using System.Collections.Generic;
using UnityEngine;
using DreamDuelArena.Gameplay.Player;

namespace DreamDuelArena.Gameplay.Pickups
{
    /// <summary>
    /// Server-only pickups, resolved after the damage of the tick, so a player killed this tick takes nothing.
    /// Items are taken on touch and only when needed: a full player leaves them. When several players touch one
    /// point, the nearest takes first and the lower id breaks a tie; what is left goes to the next one.
    /// </summary>
    public sealed class PickupSystem
    {
        private readonly MotorSettings settings;

        public PickupSystem(MotorSettings settings)
        {
            this.settings = settings;
        }

        public void Resolve(List<PickupState> pickups, List<PickupTaker> takers, List<PickupEvent> taken)
        {
            for (int i = 0; i < pickups.Count; i++)
            {
                while (pickups[i].Remaining > 0)
                {
                    int taker = FindTaker(pickups[i], takers);

                    if (taker < 0)
                        break;

                    Take(i, pickups, taker, takers, taken);
                }
            }
        }

        /// <summary>A new round puts every item back; nothing comes back within a round.</summary>
        public static void ResetRound(List<PickupState> pickups)
        {
            for (int i = 0; i < pickups.Count; i++)
                pickups[i] = pickups[i].WithRemaining(pickups[i].Initial);
        }

        /// <summary>True when the player's upright capsule comes within the pickup radius of the item.</summary>
        public bool Touches(Vector3 player, Vector3 item)
        {
            Vector2 apart = new Vector2(item.x - player.x, item.z - player.z);
            float reach = settings.Radius + settings.PickupRadius;
            bool isUnderFeet = item.y < player.y - settings.PickupRadius;
            bool isOverHead = item.y > player.y + settings.Height + settings.PickupRadius;

            return apart.magnitude <= reach && !isUnderFeet && !isOverHead;
        }

        private int FindTaker(in PickupState pickup, List<PickupTaker> takers)
        {
            int best = -1;
            float nearest = float.MaxValue;

            for (int i = 0; i < takers.Count; i++)
            {
                PickupTaker candidate = takers[i];

                if (!candidate.IsAlive || !Needs(candidate, pickup.Kind))
                    continue;

                if (!Touches(candidate.Position, pickup.Position))
                    continue;

                float distance = HorizontalDistance(candidate.Position, pickup.Position);
                bool isCloser = distance < nearest || (distance == nearest && candidate.Id < takers[best].Id);

                if (!isCloser)
                    continue;

                nearest = distance;
                best = i;
            }

            return best;
        }

        private void Take(
            int pickupIndex,
            List<PickupState> pickups,
            int takerIndex,
            List<PickupTaker> takers,
            List<PickupEvent> taken)
        {
            PickupState pickup = pickups[pickupIndex];
            PickupTaker taker = takers[takerIndex];
            int amount;

            if (pickup.Kind == PickupKind.Medkit)
            {
                amount = Mathf.Min(settings.MedkitHealAmount, taker.MaxHealth - taker.Health);
                taker.Health += amount;
                pickups[pickupIndex] = pickup.WithRemaining(pickup.Remaining - 1);
            }
            else
            {
                amount = Mathf.Min(pickup.Remaining, taker.MaxShurikens - taker.Shurikens);
                taker.Shurikens += amount;
                pickups[pickupIndex] = pickup.WithRemaining(pickup.Remaining - amount);
            }

            takers[takerIndex] = taker;
            taken.Add(new PickupEvent(pickupIndex, taker.Id, pickup.Kind, amount));
        }

        private static bool Needs(in PickupTaker taker, PickupKind kind) =>
            kind == PickupKind.Medkit ? taker.Health < taker.MaxHealth : taker.Shurikens < taker.MaxShurikens;

        private static float HorizontalDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    }
}
