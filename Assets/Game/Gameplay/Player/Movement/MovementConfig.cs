using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Movement numbers as an asset, so they can be tuned in the Inspector without recompiling.</summary>
    [CreateAssetMenu(menuName = "Dream Duel Arena/Movement Config", fileName = "MovementConfig")]
    public sealed class MovementConfig : ScriptableObject
    {
        [SerializeField] private MotorSettings settings = new MotorSettings();

        public MotorSettings Settings => settings;
    }
}
