using System.Collections.Generic;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>
    /// Applies all the damage of one tick at once. Hits are only added up, so who is listed first never matters
    /// and two players can kill each other in the same tick.
    /// </summary>
    public static class DamageSystem
    {
        public static void Resolve(IReadOnlyList<DamageEvent> events, IReadOnlyList<PlayerCombatComponent> players)
        {
            for (int i = 0; i < events.Count; i++)
            {
                DamageEvent damage = events[i];

                if (damage.Blocked)
                    continue;

                PlayerCombatComponent victim = Find(players, damage.VictimId);

                if (victim != null)
                    victim.ApplyDamage(damage.Amount);
            }
        }

        private static PlayerCombatComponent Find(IReadOnlyList<PlayerCombatComponent> players, int id)
        {
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Id == id)
                    return players[i];
            }

            return null;
        }
    }
}
