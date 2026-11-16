using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Result of one wall probe. Lateral means the wall is beside the player, not in front.</summary>
    public readonly struct WallContact
    {
        public static readonly WallContact None = new WallContact(false, Vector3.zero, false);

        public readonly bool Found;
        public readonly Vector3 Normal;
        public readonly bool IsLateral;

        public WallContact(bool found, Vector3 normal, bool isLateral)
        {
            Found = found;
            Normal = normal;
            IsLateral = isLateral;
        }
    }
}
