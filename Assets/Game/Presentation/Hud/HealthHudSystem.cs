using UnityEngine;

namespace DreamDuelArena.Presentation
{
    /// <summary>How health looks on the HUD: the share of the bar, its colour and the text.</summary>
    public static class HealthHudSystem
    {
        public const float LowHealthShare = 0.3f;

        public static readonly Color FullColor = new Color(0.25f, 0.8f, 0.35f);
        public static readonly Color LowColor = new Color(0.9f, 0.2f, 0.2f);

        public static float Share(int health, int maxHealth)
        {
            if (maxHealth <= 0)
                return 0f;

            return Mathf.Clamp01((float)health / maxHealth);
        }

        public static Color BarColor(float share) => share <= LowHealthShare ? LowColor : FullColor;

        public static string Text(int health) => health.ToString();
    }
}
