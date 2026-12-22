using UnityEngine;
using DreamDuelArena.Gameplay.Player;

namespace DreamDuelArena.Presentation
{
    /// <summary>Turns the predicted state of the local player into what the action part of the HUD shows.</summary>
    public static class ActionHudSystem
    {
        public static readonly Color DashReadyColor = new Color(0.3f, 0.75f, 1f);
        public static readonly Color DashChargingColor = new Color(0.45f, 0.45f, 0.5f);

        public static ActionHudSnapshot Create(
            in PlayerMoveState move,
            in PlayerActionState actions,
            MotorSettings settings) =>
            new ActionHudSnapshot(actions.Shurikens, settings.ShurikenMaxCount, DashShare(move, settings));

        /// <summary>Recharge progress of the dash: empty while dashing, full when the next dash may start.</summary>
        public static float DashShare(in PlayerMoveState move, MotorSettings settings)
        {
            if (move.DashTicksLeft > 0)
                return 0f;

            if (settings.DashRechargeTicks == 0)
                return 1f;

            return 1f - Mathf.Clamp01((float)move.DashCooldownTicks / settings.DashRechargeTicks);
        }

        public static string AmmoText(int shurikens, int maxShurikens) => $"Сюрикены {shurikens}/{maxShurikens}";

        public static string DashText(bool isReady) => isReady ? "Рывок готов" : "Рывок";

        public static Color DashColor(bool isReady) => isReady ? DashReadyColor : DashChargingColor;
    }
}
