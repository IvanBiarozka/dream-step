using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>
    /// The lag policy of the sword (docs/decisions/lag-policy.md): the server judges a swing against the target
    /// as the attacker saw it, but never further back than the rewind limit and never in the future.
    /// </summary>
    public static class HistoricalHitQuery
    {
        /// <summary>No view reported: judge against the present.</summary>
        public const double NoView = 0d;

        /// <summary>The tick a swing is judged at: the attacker's view tick, clamped into [now - limit, now].</summary>
        public static double AgreedTick(double viewTick, uint serverTick, int maxRewindTicks)
        {
            if (viewTick <= NoView)
                return serverTick;

            double oldest = (double)serverTick - Mathf.Max(0, maxRewindTicks);

            if (viewTick < oldest)
                return oldest;

            return viewTick > serverTick ? serverTick : viewTick;
        }

        /// <summary>
        /// The target as the attacker saw it: its past capsule, facing and block, but alive or dead as it is now,
        /// so a swing can never touch a player who has already died.
        /// </summary>
        public static Combatant AsSeen(in Combatant now, in CombatPose past) =>
            now.WithPose(past.Position, past.Yaw, past.IsLow, past.IsBlocking);

        public static int ToTicks(float seconds, int ticksPerSecond) => Mathf.RoundToInt(seconds * ticksPerSecond);
    }
}
