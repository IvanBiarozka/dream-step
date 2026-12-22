using System.Collections.Generic;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamDuelArena.Tests
{
    /// <summary>Melee resolution against real colliders: a wall between two players stops the sword.</summary>
    public sealed class CombatTests : MotorTestBase
    {
        private MeleeSystem melee;

        [SetUp]
        public void CreateMelee()
        {
            melee = new MeleeSystem(settings, SceneManager.GetActiveScene().GetPhysicsScene());
        }

        [Test]
        public void AWallBetweenThePlayersStopsTheSword()
        {
            Box(new Vector3(0f, 1.5f, 1f), new Vector3(4f, 3f, 0.2f));

            List<DamageEvent> events = Collect();

            Assert.That(events, Is.Empty);
        }

        [Test]
        public void AWallBehindTheVictimDoesNotStopTheSword()
        {
            Box(new Vector3(0f, 1.5f, 3f), new Vector3(4f, 3f, 0.2f));

            List<DamageEvent> events = Collect();

            Assert.That(events.Count, Is.EqualTo(1));
        }

        [Test]
        public void ALowObstacleBelowTheEyesDoesNotStopTheSword()
        {
            Box(new Vector3(0f, 0.25f, 1f), new Vector3(4f, 0.5f, 0.2f));

            List<DamageEvent> events = Collect();

            Assert.That(events.Count, Is.EqualTo(1));
        }

        [Test]
        public void ASlidingVictimIsHitOnlyByAimLoweredEnough()
        {
            Combatant standing = Make(2, new Vector3(0f, 0f, 2f), false);
            Combatant sliding = Make(2, new Vector3(0f, 0f, 2f), true);
            settings.MeleeRadius = 0.05f;
            melee = new MeleeSystem(settings, SceneManager.GetActiveScene().GetPhysicsScene());

            Assert.That(Collect(Attacker(), standing).Count, Is.EqualTo(1));
            Assert.That(Collect(Attacker(), sliding), Is.Empty);
        }

        private List<DamageEvent> Collect() => Collect(Attacker(), Make(2, new Vector3(0f, 0f, 2f), false));

        private List<DamageEvent> Collect(params Combatant[] combatants)
        {
            List<DamageEvent> events = new List<DamageEvent>();
            melee.Collect(combatants, events);

            return events;
        }

        private static Combatant Attacker()
        {
            PlayerMoveState move = new PlayerMoveState { Position = Vector3.zero, Yaw = 0f };
            PlayerActionState actions = new PlayerActionState { AttackPhase = AttackPhase.Active, AttackId = 1 };

            return new Combatant(1, move, actions, true, false);
        }

        private static Combatant Make(int id, Vector3 position, bool isLow)
        {
            PlayerMoveState move = new PlayerMoveState { Position = position, Yaw = 180f, IsLow = isLow };

            return new Combatant(id, move, default, true, false);
        }
    }
}
