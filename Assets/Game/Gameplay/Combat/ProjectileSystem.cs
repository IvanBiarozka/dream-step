using System.Collections.Generic;
using UnityEngine;
using DreamDuelArena.Gameplay.Player;

namespace DreamDuelArena.Gameplay.Combat
{
    /// <summary>
    /// Server-only flight of the shurikens: a constant speed straight line, no gravity and no ricochet. Each tick a
    /// shuriken sweeps a sphere along its step; the nearest of an opponent and a wall stops it. Only the state of the
    /// players at the start of the resolution is read, so their order cannot change the outcome.
    /// </summary>
    public sealed class ProjectileSystem
    {
        // A safety cap; the stock of three per player keeps the real number far lower.
        public const int MaxProjectiles = 32;

        // The block sees a shuriken coming from a point this far back along its path.
        private const float BlockLookBackMetres = 1f;

        private readonly List<ProjectileState> projectiles = new List<ProjectileState>();
        private readonly MotorSettings settings;
        private readonly PhysicsScene physics;

        public ProjectileSystem(MotorSettings settings, PhysicsScene physics)
        {
            this.settings = settings;
            this.physics = physics;
        }

        public IReadOnlyList<ProjectileState> Projectiles => projectiles;

        /// <summary>Starts a shuriken from the thrower's eyes along its aim; false when the cap is reached.</summary>
        public bool TrySpawn(in Combatant thrower, ushort throwId, out ProjectileState spawned)
        {
            Vector3 origin = thrower.Position + Vector3.up * PlayerCameraSystem.EyeHeight;
            Vector3 direction = MeleeGeometry.Aim(thrower.Yaw, thrower.Pitch);
            spawned = new ProjectileState(thrower.Id, throwId, origin, direction, settings.ShurikenLifetimeTicks);

            if (projectiles.Count >= MaxProjectiles)
                return false;

            projectiles.Add(spawned);

            return true;
        }

        /// <summary>Moves every shuriken one tick; hits go to events, vanished shurikens to ended.</summary>
        public void Step(
            IReadOnlyList<Combatant> combatants,
            float deltaTime,
            List<DamageEvent> events,
            List<ProjectileEnd> ended)
        {
            float length = settings.ShurikenSpeed * deltaTime;
            int kept = 0;

            for (int i = 0; i < projectiles.Count; i++)
            {
                ProjectileState projectile = projectiles[i];

                if (TryStop(projectile, combatants, length, events, out ProjectileEnd end))
                {
                    ended.Add(end);
                    continue;
                }

                ProjectileState moved = projectile.MovedTo(projectile.Position + projectile.Direction * length);

                if (moved.TicksLeft == 0)
                {
                    ended.Add(new ProjectileEnd(moved, moved.Position, ProjectileEndReason.Expired));
                    continue;
                }

                projectiles[kept] = moved;
                kept++;
            }

            projectiles.RemoveRange(kept, projectiles.Count - kept);
        }

        public void Clear() => projectiles.Clear();

        private bool TryStop(
            in ProjectileState projectile,
            IReadOnlyList<Combatant> combatants,
            float length,
            List<DamageEvent> events,
            out ProjectileEnd end)
        {
            float wallDistance = WallDistance(projectile, length);
            bool hitsPlayer = TryFindVictim(combatants, projectile, length, out Combatant victim, out float distance);

            if (hitsPlayer && distance <= wallDistance)
            {
                DamageEvent hit = CreateEvent(projectile, victim);
                ProjectileEndReason reason = hit.Blocked ? ProjectileEndReason.Blocked : ProjectileEndReason.Player;
                events.Add(hit);
                end = new ProjectileEnd(projectile, projectile.Position + projectile.Direction * distance, reason);

                return true;
            }

            Vector3 wallPoint = projectile.Position + projectile.Direction * wallDistance;
            end = new ProjectileEnd(projectile, wallPoint, ProjectileEndReason.World);

            return wallDistance <= length;
        }

        private float WallDistance(in ProjectileState projectile, float length)
        {
            bool hitsWall = physics.SphereCast(
                projectile.Position,
                settings.ShurikenRadius,
                projectile.Direction,
                out RaycastHit hit,
                length,
                settings.CollisionMask,
                QueryTriggerInteraction.Ignore);

            return hitsWall ? hit.distance : float.MaxValue;
        }

        private bool TryFindVictim(
            IReadOnlyList<Combatant> combatants,
            in ProjectileState projectile,
            float length,
            out Combatant victim,
            out float nearest)
        {
            bool found = false;
            nearest = float.MaxValue;
            victim = default;

            for (int i = 0; i < combatants.Count; i++)
            {
                Combatant candidate = combatants[i];

                if (candidate.Id == projectile.OwnerId || !candidate.IsAlive)
                    continue;

                if (!Touches(projectile, length, candidate, out float distance))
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

        private bool Touches(in ProjectileState projectile, float length, in Combatant candidate, out float distance)
        {
            float height = candidate.IsLow ? settings.SlideHeight : settings.Height;
            Vector3 bottom = candidate.Position + Vector3.up * settings.Radius;
            Vector3 top = candidate.Position + Vector3.up * (height - settings.Radius);

            return MeleeGeometry.TrySweep(
                projectile.Position,
                projectile.Direction,
                length,
                settings.ShurikenRadius,
                bottom,
                top,
                settings.Radius,
                out distance);
        }

        private DamageEvent CreateEvent(in ProjectileState projectile, in Combatant victim)
        {
            Vector3 source = projectile.Position - projectile.Direction * BlockLookBackMetres;
            float halfAngle = settings.BlockHalfAngleDegrees;
            bool blocked = victim.IsBlocking && BlockSystem.IsBlocked(victim.Position, victim.Yaw, source, halfAngle);

            return new DamageEvent(
                projectile.OwnerId,
                victim.Id,
                projectile.ThrowId,
                settings.ShurikenDamage,
                blocked,
                DamageKind.Shuriken);
        }
    }
}
