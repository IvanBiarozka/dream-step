using UnityEngine;

namespace DreamDuelArena.Gameplay.Pickups
{
    /// <summary>
    /// What pickup resolution needs to know about a player. Health and stock change while one tick is resolved,
    /// so a player touching two items takes the second one with what the first left room for.
    /// </summary>
    public struct PickupTaker
    {
        public int Id;
        public Vector3 Position;
        public bool IsAlive;
        public int Health;
        public int MaxHealth;
        public int Shurikens;
        public int MaxShurikens;

        public PickupTaker(
            int id,
            Vector3 position,
            bool isAlive,
            int health,
            int maxHealth,
            int shurikens,
            int maxShurikens)
        {
            Id = id;
            Position = position;
            IsAlive = isAlive;
            Health = health;
            MaxHealth = maxHealth;
            Shurikens = shurikens;
            MaxShurikens = maxShurikens;
        }
    }
}
