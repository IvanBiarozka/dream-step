using UnityEngine;

namespace DreamDuelArena.Gameplay.Pickups
{
    /// <summary>
    /// An item point placed on the map: its kind, how many items it holds at the start of a round and one visible
    /// object per item. The server decides what is left; this only shows it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PickupComponent : MonoBehaviour
    {
        [SerializeField] private PickupKind kind;
        [SerializeField] private GameObject[] items = new GameObject[0];

        [Tooltip("Medkit only: health this medkit restores, never above the player's maximum.")]
        [Min(0)]
        [SerializeField] private int healAmount = 40;

        public PickupKind Kind => kind;
        public int Count => items.Length;
        public int HealAmount => healAmount;

        public PickupState ToState() => new PickupState(kind, transform.position, Count, Count, healAmount);

        public void ShowRemaining(int remaining)
        {
            for (int i = 0; i < items.Length; i++)
                items[i].SetActive(i < remaining);
        }
    }
}
