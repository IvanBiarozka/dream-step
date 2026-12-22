using System.Collections.Generic;
using DreamDuelArena.Gameplay.Player;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>
    /// Finds the sword hits of one tick. Every attacker in the Active phase sweeps a sphere along its aim; the
    /// nearest opponent it touches, with no wall in between, takes the hit (or blocks it). Only the state at the
    /// start of the resolution is read, so the order of the players cannot change the outcome.
    /// </summary>
    public sealed class MeleeSystem
    {
        private readonly MotorSettings settings;
        private readonly PhysicsScene physics;

        public MeleeSystem(MotorSettings settings, PhysicsScene physics)
        {
            this.settings = settings;
            this.physics = physics;
        }

        /// <summary>Every swing against the present: the current-tick baseline.</summary>
        public void Collect(IReadOnlyList<Combatant> combatants, List<DamageEvent> events)
        {
            for (int i = 0; i < combatants.Count; i++)
                CollectFor(combatants[i], combatants, events);
        }

        /// <summary>
        /// One attacker's swing against the targets as given; with the lag policy the server passes them as the
        /// attacker saw them. The attacker itself may be in the list and is skipped.
        /// </summary>
        public void CollectFor(in Combatant attacker, IReadOnlyList<Combatant> targets, List<DamageEvent> events)
        {
            if (!IsSwinging(attacker))
                return;

            if (TryFindVictim(targets, attacker, out Combatant victim))
                events.Add(CreateEvent(attacker, victim));
        }

        public static bool IsSwinging(in Combatant attacker) =>
            attacker.IsAlive && attacker.AttackPhase == AttackPhase.Active && !attacker.AlreadyHit;

        private bool TryFindVictim(IReadOnlyList<Combatant> combatants, in Combatant attacker, out Combatant victim)
        {
            Vector3 origin = attacker.Position + Vector3.up * PlayerCameraSystem.EyeHeight;
            Vector3 direction = MeleeGeometry.Aim(attacker.Yaw, attacker.Pitch);
            float nearest = float.MaxValue;
            bool found = false;
            victim = default;

            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant candidate = combatants[i];

                if (candidate.Id == attacker.Id || !candidate.IsAlive)
                    continue;

                if (!Touches(origin, direction, candidate, out float distance))
                    continue;

                bool isCloser = distance < nearest || (distance == nearest && candidate.Id < victim.Id);

                if (!isCloser)
                    continue;

                nearest = distance;
                victim = candidate;
                found = true;
            }

            return found;
        }

        private bool Touches(Vector3 origin, Vector3 direction, in Combatant candidate, out float distance)
        {
            float height = candidate.IsLow ? settings.SlideHeight : settings.Height;
            Vector3 bottom = candidate.Position + Vector3.up * settings.Radius;
            Vector3 top = candidate.Position + Vector3.up * (height - settings.Radius);

            bool touches = MeleeGeometry.TrySweep(
                origin,
                direction,
                settings.MeleeRange,
                settings.MeleeRadius,
                bottom,
                top,
                settings.Radius,
                out distance);

            return touches && !IsOccluded(origin, direction, distance);
        }

        private bool IsOccluded(Vector3 origin, Vector3 direction, float distance)
        {
            if (distance <= 0f)
                return false;

            return physics.Raycast(
                origin,
                direction,
                out RaycastHit _,
                distance,
                settings.CollisionMask,
                QueryTriggerInteraction.Ignore);
        }

        private DamageEvent CreateEvent(in Combatant attacker, in Combatant victim)
        {
            float halfAngle = settings.BlockHalfAngleDegrees;
            bool blocked = victim.IsBlocking
                && BlockSystem.IsBlocked(victim.Position, victim.Yaw, attacker.Position, halfAngle);

            return new DamageEvent(attacker.Id, victim.Id, attacker.AttackId, settings.MeleeDamage, blocked);
        }
    }
}
