using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>The block covers a sector in front of the player; only the horizontal direction counts.</summary>
    public static class BlockSystem
    {
        private const float MinHorizontalDistance = 1e-3f;

        /// <summary>
        /// True when an attacker standing at attackerPosition is inside the sector the victim faces.
        /// An attacker straight above or below has no horizontal direction and counts as in front.
        /// </summary>
        public static bool IsBlocked(
            Vector3 victimPosition,
            float victimYaw,
            Vector3 attackerPosition,
            float halfAngleDegrees)
        {
            Vector2 toAttacker = new Vector2(
                attackerPosition.x - victimPosition.x,
                attackerPosition.z - victimPosition.z);

            if (toAttacker.magnitude < MinHorizontalDistance)
                return true;

            float yawRadians = victimYaw * Mathf.Deg2Rad;
            Vector2 facing = new Vector2(Mathf.Sin(yawRadians), Mathf.Cos(yawRadians));

            return Vector2.Angle(facing, toAttacker) <= halfAngleDegrees;
        }
    }
}
