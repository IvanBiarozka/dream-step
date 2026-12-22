using System.Collections.Generic;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamDuelArena.Tests
{
    /// <summary>Server flight of the shurikens against real colliders: hits, block, walls, speed, lifetime.</summary>
    public sealed class ProjectileTests : MotorTestBase
    {
        private const int EnoughTicks = 60;

        private readonly List<DamageEvent> events = new List<DamageEvent>();
        private readonly List<ProjectileEnd> ended = new List<ProjectileEnd>();
        private ProjectileSystem projectiles;

        [SetUp]
        public void CreateProjectiles()
        {
            projectiles = new ProjectileSystem(settings, SceneManager.GetActiveScene().GetPhysicsScene());
            events.Clear();
            ended.Clear();
        }

        [Test]
        public void AShurikenHitsTheOpponentForTenDamage()
        {
            Throw(Thrower(0f));

            Fly(EnoughTicks, Thrower(0f), Victim(180f, false));

            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Amount, Is.EqualTo(10));
            Assert.That(events[0].Kind, Is.EqualTo(DamageKind.Shuriken));
            Assert.That(events[0].Blocked, Is.False);
            Assert.That(ended[0].Reason, Is.EqualTo(ProjectileEndReason.Player));
            Assert.That(projectiles.Projectiles, Is.Empty);
        }

        [Test]
        public void ABlockedShurikenVanishesWithoutDamage()
        {
            Throw(Thrower(0f));

            Fly(EnoughTicks, Thrower(0f), Victim(180f, true));

            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Blocked, Is.True);
            Assert.That(ended[0].Reason, Is.EqualTo(ProjectileEndReason.Blocked));
            Assert.That(projectiles.Projectiles, Is.Empty);
        }

        [Test]
        public void ABlockFacingAwayDoesNotStopAShuriken()
        {
            Throw(Thrower(0f));

            Fly(EnoughTicks, Thrower(0f), Victim(0f, true));

            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Blocked, Is.False);
        }

        [Test]
        public void AWallBetweenThePlayersStopsTheShuriken()
        {
            Box(new Vector3(0f, 1.5f, 3f), new Vector3(4f, 3f, 0.2f));
            Throw(Thrower(0f));

            Fly(EnoughTicks, Thrower(0f), Victim(180f, false));

            Assert.That(events, Is.Empty);
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Reason, Is.EqualTo(ProjectileEndReason.World));
            Assert.That(ended[0].Position.z, Is.LessThan(3f));
        }

        [Test]
        public void AShurikenFliesStraightAtAConstantSpeed()
        {
            Throw(Thrower(0f));

            Fly(30, Thrower(0f));

            ProjectileState flying = projectiles.Projectiles[0];
            Assert.That(flying.Position.z, Is.EqualTo(settings.ShurikenSpeed * 30 * Dt).Within(1e-3f));
            Assert.That(flying.Position.y, Is.EqualTo(PlayerCameraSystem.EyeHeight).Within(1e-4f), "no gravity");
        }

        [Test]
        public void AShurikenVanishesAfterItsLifetime()
        {
            Throw(Thrower(0f));

            Fly(settings.ShurikenLifetimeTicks - 1, Thrower(0f));
            int flyingBeforeTheEnd = projectiles.Projectiles.Count;
            Fly(1, Thrower(0f));

            Assert.That(flyingBeforeTheEnd, Is.EqualTo(1));
            Assert.That(ended.Count, Is.EqualTo(1));
            Assert.That(ended[0].Reason, Is.EqualTo(ProjectileEndReason.Expired));
        }

        [Test]
        public void TheThrowerIsNeverHitByItsOwnShuriken()
        {
            Combatant lookingDown = Thrower(0f, -89f);
            Throw(lookingDown);

            Fly(EnoughTicks, lookingDown);

            Assert.That(events, Is.Empty);
            Assert.That(ended[0].Reason, Is.EqualTo(ProjectileEndReason.World), "it hits the floor");
        }

        [Test]
        public void TheSpawnCapRefusesExtraShurikens()
        {
            for (int i = 0; i < ProjectileSystem.MaxProjectiles; i++)
                Throw(Thrower(0f), (ushort)(i + 1));

            bool spawned = projectiles.TrySpawn(Thrower(0f), ushort.MaxValue, out ProjectileState _);

            Assert.That(spawned, Is.False);
            Assert.That(projectiles.Projectiles.Count, Is.EqualTo(ProjectileSystem.MaxProjectiles));
        }

        private void Throw(in Combatant thrower, ushort throwId = 1)
        {
            bool spawned = projectiles.TrySpawn(thrower, throwId, out ProjectileState _);
            Assert.That(spawned, Is.True);
        }

        private void Fly(int ticks, params Combatant[] combatants)
        {
            for (int i = 0; i < ticks; i++)
                projectiles.Step(combatants, Dt, events, ended);
        }

        private static Combatant Thrower(float yaw, float pitch = 0f)
        {
            PlayerMoveState move = new PlayerMoveState { Position = Vector3.zero, Yaw = yaw, Pitch = pitch };

            return new Combatant(1, move, default, true, false);
        }

        private static Combatant Victim(float yaw, bool isBlocking)
        {
            PlayerMoveState move = new PlayerMoveState { Position = new Vector3(0f, 0f, 8f), Yaw = yaw };
            PlayerActionState actions = new PlayerActionState { IsBlocking = isBlocking };

            return new Combatant(2, move, actions, true, false);
        }
    }
}
