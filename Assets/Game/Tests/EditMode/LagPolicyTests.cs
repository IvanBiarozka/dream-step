using System.Collections.Generic;
using UnityEngine;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Server;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>The sword's lag policy: agreed tick, bounded history, swings judged against the past.</summary>
    public sealed class LagPolicyTests
    {
        private const int AttackerId = 1;
        private const int TargetId = 2;
        private const int MaxRewind = 15;
        private const uint Now = 1000;
        private const uint Round = 3;

        private static readonly Vector3 InFront = new Vector3(0f, 0f, 1.5f);
        private static readonly Vector3 AwayToTheSide = new Vector3(3f, 0f, 1.5f);

        private MotorSettings settings;
        private MeleeSystem melee;
        private List<DamageEvent> events;

        [SetUp]
        public void SetUp()
        {
            settings = new MotorSettings();
            melee = new MeleeSystem(settings, Physics.defaultPhysicsScene);
            events = new List<DamageEvent>();
        }

        [TestCase(0d, 1000d)]
        [TestCase(990.5d, 990.5d)]
        [TestCase(1003d, 1000d)]
        [TestCase(900d, 985d)]
        public void TheAgreedTickIsTheViewClampedIntoTheLimit(double view, double expected)
        {
            Assert.That(HistoricalHitQuery.AgreedTick(view, Now, MaxRewind), Is.EqualTo(expected));
        }

        [Test]
        public void TheHistoryBlendsPositionsButKeepsTheEarlierBlock()
        {
            CombatHistory history = new CombatHistory();
            history.Record(TargetId, 10, Round, new CombatPose(Vector3.zero, 0f, false, true));
            history.Record(TargetId, 11, Round, new CombatPose(new Vector3(1f, 0f, 0f), 0f, false, false));

            bool isFound = history.TryQuery(TargetId, 10.25d, Round, out CombatPose pose);

            Assert.That(isFound, Is.True);
            Assert.That(pose.Position.x, Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(pose.IsBlocking, Is.True);
        }

        [Test]
        public void TheHistoryNeverReachesIntoAnotherRound()
        {
            CombatHistory history = new CombatHistory();
            history.Record(TargetId, 10, Round - 1, new CombatPose(Vector3.zero, 0f, false, false));
            history.Record(TargetId, 11, Round, new CombatPose(Vector3.one, 0f, false, false));

            Assert.That(history.TryQuery(TargetId, 10.5d, Round, out CombatPose _), Is.False);
            Assert.That(history.TryQuery(TargetId, 11d, Round, out CombatPose _), Is.True);
        }

        [Test]
        public void TheHistoryIsBounded()
        {
            CombatHistory history = new CombatHistory();

            for (uint tick = 1; tick <= CombatHistory.Capacity + 10; tick++)
                history.Record(TargetId, tick, Round, new CombatPose(Vector3.zero, 0f, false, false));

            Assert.That(history.TryQuery(TargetId, 5d, Round, out CombatPose _), Is.False);
            Assert.That(history.TryQuery(TargetId, CombatHistory.Capacity + 10, Round, out CombatPose _), Is.True);
            Assert.That(history.TryQuery(TargetId, CombatHistory.Capacity + 11, Round, out CombatPose _), Is.False);
        }

        [Test]
        public void ASwingHitsWhereTheAttackerSawTheTarget()
        {
            Combatant now = Target(AwayToTheSide, false, true);
            Combatant seen = HistoricalHitQuery.AsSeen(now, new CombatPose(InFront, 180f, false, false));

            melee.CollectFor(Attacker(false), new[] { now }, events);
            int atPresent = events.Count;
            melee.CollectFor(Attacker(false), new[] { seen }, events);

            Assert.That(atPresent, Is.Zero);
            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].VictimId, Is.EqualTo(TargetId));
        }

        [Test]
        public void ATargetWhoIsDeadNowCannotBeHitInThePast()
        {
            Combatant now = Target(AwayToTheSide, false, false);
            Combatant seen = HistoricalHitQuery.AsSeen(now, new CombatPose(InFront, 180f, false, false));

            melee.CollectFor(Attacker(false), new[] { seen }, events);

            Assert.That(events, Is.Empty);
        }

        [Test]
        public void TheBlockComesFromTheSameMomentAsThePosition()
        {
            Combatant now = Target(InFront, false, true);
            Combatant seen = HistoricalHitQuery.AsSeen(now, new CombatPose(InFront, 180f, false, true));

            melee.CollectFor(Attacker(false), new[] { seen }, events);

            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Blocked, Is.True);
        }

        [Test]
        public void AResolvedSwingDoesNotHitTwice()
        {
            Combatant seen = HistoricalHitQuery.AsSeen(
                Target(AwayToTheSide, false, true),
                new CombatPose(InFront, 180f, false, false));

            melee.CollectFor(Attacker(true), new[] { seen }, events);

            Assert.That(events, Is.Empty);
        }

        private Combatant Attacker(bool alreadyHit)
        {
            PlayerMoveState move = new PlayerMoveState { Position = Vector3.zero, Yaw = 0f };
            PlayerActionState actions = new PlayerActionState { AttackPhase = AttackPhase.Active, AttackId = 7 };

            return new Combatant(AttackerId, move, actions, true, alreadyHit);
        }

        private static Combatant Target(Vector3 position, bool isBlocking, bool isAlive)
        {
            PlayerMoveState move = new PlayerMoveState { Position = position, Yaw = 180f };
            PlayerActionState actions = new PlayerActionState { IsBlocking = isBlocking };

            return new Combatant(TargetId, move, actions, isAlive, false);
        }
    }
}
