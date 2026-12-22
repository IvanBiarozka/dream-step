using DreamDuelArena.Gameplay.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// The health bar of the local player or of the opponent. It redraws only when the health changes (event), so
    /// it needs no Update. The bar is a rectangle whose right anchor follows the share of health.
    /// </summary>
    public sealed class HealthHudComponent : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [SerializeField] private Text label;

        [Tooltip("Shows the opponent's health instead of the local player's.")]
        [SerializeField] private bool isOpponent;

        private PlayerCombatComponent bound;

        public bool IsOpponent => isOpponent;
        public float FillShare { get; private set; }
        public string DisplayedText => label != null ? label.text : string.Empty;

        public void Bind(PlayerCombatComponent combat)
        {
            Unbind();
            bound = combat;
            bound.HealthChanged += OnHealthChanged;
            Show(bound.Health, bound.MaxHealth);
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            if (bound == null)
                return;

            bound.HealthChanged -= OnHealthChanged;
            bound = null;
        }

        private void OnHealthChanged(int health, int maxHealth) => Show(health, maxHealth);

        private void Show(int health, int maxHealth)
        {
            FillShare = HealthHudSystem.Share(health, maxHealth);
            fill.anchorMax = new Vector2(FillShare, 1f);
            fillImage.color = HealthHudSystem.BarColor(FillShare);
            label.text = HealthHudSystem.Text(health);
        }
    }
}
