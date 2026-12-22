using System.Collections.Generic;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests.EditMode
{
    public sealed class CombatRulesTests
    {
        private readonly List<GameObject> created = new List<GameObject>();
        private MotorSettings settings;

        [SetUp]
        public void SetUp()
        {
            settings = new MotorSettings();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in created)
                Object.DestroyImmediate(go);

            created.Clear();
        }

        // Block sector

        [TestCase(0f, true)]
        [TestCase(59f, true)]
        [TestCase(-59f, true)]
        [TestCase(61f, false)]
        [TestCase(-61f, false)]
        [TestCase(90f, false)]
        [TestCase(180f, false)]
        public void BlockCoversSixtyDegreesEachSideOfTheFacing(float attackerAngle, bool expected)
        {
            Vector3 attacker = AroundVictim(attackerAngle, 2f);

            bool blocked = BlockSystem.IsBlocked(Vector3.zero, 0f, attacker, settings.BlockHalfAngleDegrees);

            Assert.That(blocked, Is.EqualTo(expected));
        }

        [Test]
        public void BlockFollowsTheVictimYaw()
        {
            Vector3 attackerOnTheRight = new Vector3(2f, 0f, 0f);

            Assert.That(BlockSystem.IsBlocked(Vector3.zero, 0f, attackerOnTheRight, 60f), Is.False);
            Assert.That(BlockSystem.IsBlocked(Vector3.zero, 90f, attackerOnTheRight, 60f), Is.True);
        }

        [Test]
        public void BlockWorksAgainstAnAttackerDirectlyAbove()
        {
            Vector3 above = new Vector3(0f, 3f, 0f);

            Assert.That(BlockSystem.IsBlocked(Vector3.zero, 123f, above, 60f), Is.True);
        }

        [Test]
        public void BlockIgnoresTheHeightDifference()
        {
            Vector3 aboveAndInFront = new Vector3(0f, 5f, 2f);
            Vector3 aboveAndBehind = new Vector3(0f, 5f, -2f);

            Assert.That(BlockSystem.IsBlocked(Vector3.zero, 0f, aboveAndInFront, 60f), Is.True);
            Assert.That(BlockSystem.IsBlocked(Vector3.zero, 0f, aboveAndBehind, 60f), Is.False);
        }

        // Sweep geometry

        [Test]
        public void ASweepAlongTheAimHitsACapsuleInRange()
        {
            bool hit = Sweep(new Vector3(0f, 0f, 2f), out float distance);

            Assert.That(hit, Is.True);
            Assert.That(distance, Is.InRange(1.9f, 2.1f));
        }

        [Test]
        public void ASweepMissesACapsuleBeyondTheRange()
        {
            Assert.That(Sweep(new Vector3(0f, 0f, settings.MeleeRange + 1f), out float _), Is.False);
        }

        [Test]
        public void ASweepMissesACapsuleOffToTheSide()
        {
            Assert.That(Sweep(new Vector3(2f, 0f, 2f), out float _), Is.False);
        }

        [Test]
        public void TheSweepRadiusDecidesHowFarOffAimStillHits()
        {
            float offset = settings.Radius + settings.MeleeRadius - 0.05f;
            Vector3 justInside = new Vector3(offset, 0f, 2f);
            Vector3 justOutside = new Vector3(offset + 0.1f, 0f, 2f);

            Assert.That(Sweep(justInside, out float _), Is.True);
            Assert.That(Sweep(justOutside, out float _), Is.False);

            settings.MeleeRadius = 0.05f;

            Assert.That(Sweep(justInside, out float _), Is.False);
        }

        [Test]
        public void AimPitchedUpMissesAPlayerStandingInFront()
        {
            Vector3 direction = MeleeGeometry.Aim(0f, 60f);

            bool hit = MeleeGeometry.TrySweep(
                Eye(),
                direction,
                settings.MeleeRange,
                settings.MeleeRadius,
                new Vector3(0f, settings.Radius, 2f),
                new Vector3(0f, settings.Height - settings.Radius, 2f),
                settings.Radius,
                out float _);

            Assert.That(hit, Is.False);
        }

        [Test]
        public void AimFollowsYawAndPitch()
        {
            Assert.That(Vector3.Distance(MeleeGeometry.Aim(0f, 0f), Vector3.forward), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(MeleeGeometry.Aim(90f, 0f), Vector3.right), Is.LessThan(1e-5f));
            Assert.That(MeleeGeometry.Aim(0f, 45f).y, Is.GreaterThan(0.7f));
        }

        // Melee resolution (no walls in the physics scene)

        [Test]
        public void ASwingInItsActivePhaseHitsTheOpponentInFront()
        {
            List<DamageEvent> events = Collect(Attacker(1, 0f), Victim(2, new Vector3(0f, 0f, 2f)));

            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].AttackerId, Is.EqualTo(1));
            Assert.That(events[0].VictimId, Is.EqualTo(2));
            Assert.That(events[0].Amount, Is.EqualTo(settings.MeleeDamage));
            Assert.That(events[0].Blocked, Is.False);
        }

        [TestCase(AttackPhase.None)]
        [TestCase(AttackPhase.Windup)]
        [TestCase(AttackPhase.Recovery)]
        public void OnlyTheActivePhaseHits(AttackPhase phase)
        {
            Combatant attacker = Make(1, Vector3.zero, 0f, phase: phase, attackId: 1);

            Assert.That(Collect(attacker, Victim(2, new Vector3(0f, 0f, 2f))), Is.Empty);
        }

        [Test]
        public void ASwingThatAlreadyLandedDoesNotHitAgain()
        {
            Combatant attacker = Make(1, Vector3.zero, 0f, phase: AttackPhase.Active, attackId: 3, alreadyHit: true);

            Assert.That(Collect(attacker, Victim(2, new Vector3(0f, 0f, 2f))), Is.Empty);
        }

        [Test]
        public void ADeadAttackerOrVictimTakesNoPart()
        {
            Combatant deadAttacker = Make(1, Vector3.zero, 0f, phase: AttackPhase.Active, attackId: 1, alive: false);
            Combatant deadVictim = Make(2, new Vector3(0f, 0f, 2f), 180f, alive: false);

            Assert.That(Collect(deadAttacker, Victim(2, new Vector3(0f, 0f, 2f))), Is.Empty);
            Assert.That(Collect(Attacker(1, 0f), deadVictim), Is.Empty);
        }

        [Test]
        public void AHeldBlockFacingTheAttackerBlocksTheHit()
        {
            Combatant victim = Make(2, new Vector3(0f, 0f, 2f), 180f, blocking: true);

            List<DamageEvent> events = Collect(Attacker(1, 0f), victim);

            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].Blocked, Is.True);
        }

        [Test]
        public void ABlockFacingAwayDoesNotHelp()
        {
            Combatant victim = Make(2, new Vector3(0f, 0f, 2f), 0f, blocking: true);

            List<DamageEvent> events = Collect(Attacker(1, 0f), victim);

            Assert.That(events[0].Blocked, Is.False);
        }

        [Test]
        public void TheNearestOpponentIsHit()
        {
            Combatant near = Victim(2, new Vector3(0f, 0f, 1.5f));
            Combatant far = Victim(3, new Vector3(0f, 0f, 2.3f));

            List<DamageEvent> events = Collect(Attacker(1, 0f), far, near);

            Assert.That(events.Count, Is.EqualTo(1));
            Assert.That(events[0].VictimId, Is.EqualTo(2));
        }

        [Test]
        public void TheOrderOfThePlayersDoesNotChangeTheEvents()
        {
            Combatant first = Make(1, new Vector3(0f, 0f, 0f), 0f, phase: AttackPhase.Active, attackId: 1);
            Combatant second = Make(2, new Vector3(0f, 0f, 2f), 180f, phase: AttackPhase.Active, attackId: 1);

            List<DamageEvent> forward = Collect(first, second);
            List<DamageEvent> backward = Collect(second, first);

            Assert.That(forward.Count, Is.EqualTo(2));
            Assert.That(backward.Count, Is.EqualTo(2));
            Assert.That(Describe(forward), Is.EquivalentTo(Describe(backward)));
        }

        // Damage

        [Test]
        public void FiveHitsOfTwentyKillAFullHealthPlayer()
        {
            PlayerCombatComponent victim = Combat(2);
            List<DamageEvent> hit = new List<DamageEvent> { new DamageEvent(1, 2, 1, settings.MeleeDamage, false) };

            for (int i = 0; i < 4; i++)
                DamageSystem.Resolve(hit, new[] { victim });

            Assert.That(victim.Health, Is.EqualTo(20));
            Assert.That(victim.IsAlive, Is.True);

            DamageSystem.Resolve(hit, new[] { victim });

            Assert.That(victim.Health, Is.EqualTo(0));
            Assert.That(victim.IsAlive, Is.False);
        }

        [Test]
        public void HealthNeverGoesBelowZero()
        {
            PlayerCombatComponent victim = Combat(2);
            List<DamageEvent> huge = new List<DamageEvent> { new DamageEvent(1, 2, 1, 5000, false) };

            DamageSystem.Resolve(huge, new[] { victim });

            Assert.That(victim.Health, Is.EqualTo(0));
        }

        [Test]
        public void ABlockedHitDoesNoDamage()
        {
            PlayerCombatComponent victim = Combat(2);
            List<DamageEvent> blocked = new List<DamageEvent> { new DamageEvent(1, 2, 1, 20, true) };

            DamageSystem.Resolve(blocked, new[] { victim });

            Assert.That(victim.Health, Is.EqualTo(victim.MaxHealth));
        }

        [Test]
        public void TwoPlayersCanKillEachOtherInTheSameTick()
        {
            PlayerCombatComponent a = Combat(1);
            PlayerCombatComponent b = Combat(2);
            a.SetHealth(20);
            b.SetHealth(20);
            List<DamageEvent> events = new List<DamageEvent>
            {
                new DamageEvent(1, 2, 1, 20, false),
                new DamageEvent(2, 1, 1, 20, false),
            };

            DamageSystem.Resolve(events, new[] { a, b });

            Assert.That(a.IsAlive, Is.False);
            Assert.That(b.IsAlive, Is.False);
        }

        [Test]
        public void TheOrderOfTheEventsDoesNotChangeTheHealth()
        {
            PlayerCombatComponent a = Combat(1);
            PlayerCombatComponent b = Combat(2);
            DamageEvent toA = new DamageEvent(2, 1, 1, 20, false);
            DamageEvent toB = new DamageEvent(1, 2, 1, 20, false);

            DamageSystem.Resolve(new List<DamageEvent> { toA, toB, toB }, new[] { a, b });
            int aFirst = a.Health;
            int bFirst = b.Health;
            a.Initialize(1, settings);
            b.Initialize(2, settings);
            DamageSystem.Resolve(new List<DamageEvent> { toB, toB, toA }, new[] { a, b });

            Assert.That(a.Health, Is.EqualTo(aFirst));
            Assert.That(b.Health, Is.EqualTo(bFirst));
        }

        [Test]
        public void ASwingIsRememberedAsLandedAndANewSwingIsNot()
        {
            PlayerCombatComponent attacker = Combat(1);

            Assert.That(attacker.HasHit(1), Is.False);

            attacker.RecordHit(1);

            Assert.That(attacker.HasHit(1), Is.True);
            Assert.That(attacker.HasHit(2), Is.False);
            Assert.That(attacker.HasHit(0), Is.False);
        }

        [Test]
        public void ConfiguredHealthAndDamageAreUsed()
        {
            settings.MaxHealth = 50;
            settings.MeleeDamage = 25;
            PlayerCombatComponent victim = Combat(2);
            List<DamageEvent> hit = new List<DamageEvent> { new DamageEvent(1, 2, 1, settings.MeleeDamage, false) };

            DamageSystem.Resolve(hit, new[] { victim });
            DamageSystem.Resolve(hit, new[] { victim });

            Assert.That(victim.IsAlive, Is.False);
        }

        [Test]
        public void EverySwingGetsItsOwnNumberStartingAtOne()
        {
            PlayerActionSystem system = new PlayerActionSystem(settings);
            PlayerActionState actions = default;
            PlayerMoveState move = default;
            PlayerInputFrame attack = new PlayerInputFrame(
                1, 1, 1, 0f, 0f, 0f, 0f, InputButtons.None, InputButtons.Attack, InputButtons.None);
            PlayerInputFrame idle = new PlayerInputFrame(
                1, 1, 1, 0f, 0f, 0f, 0f, InputButtons.None, InputButtons.None, InputButtons.None);

            system.Step(ref actions, move, attack);
            Assert.That(actions.AttackId, Is.EqualTo(1));

            for (int i = 0; i < settings.AttackIntervalTicks; i++)
                system.Step(ref actions, move, idle);

            system.Step(ref actions, move, attack);
            Assert.That(actions.AttackId, Is.EqualTo(2));
        }

        private Vector3 AroundVictim(float angleDegrees, float distance)
        {
            float radians = angleDegrees * Mathf.Deg2Rad;

            return new Vector3(Mathf.Sin(radians) * distance, 0f, Mathf.Cos(radians) * distance);
        }

        private Vector3 Eye() => Vector3.up * PlayerCameraSystem.EyeHeight;

        private bool Sweep(Vector3 victimFeet, out float distance) => MeleeGeometry.TrySweep(
            Eye(),
            Vector3.forward,
            settings.MeleeRange,
            settings.MeleeRadius,
            victimFeet + Vector3.up * settings.Radius,
            victimFeet + Vector3.up * (settings.Height - settings.Radius),
            settings.Radius,
            out distance);

        private Combatant Make(
            int id,
            Vector3 position,
            float yaw,
            AttackPhase phase = AttackPhase.None,
            ushort attackId = 0,
            bool blocking = false,
            bool alive = true,
            bool alreadyHit = false)
        {
            PlayerMoveState move = new PlayerMoveState { Position = position, Yaw = yaw };
            PlayerActionState actions = new PlayerActionState
            {
                AttackPhase = phase,
                AttackId = attackId,
                IsBlocking = blocking,
            };

            return new Combatant(id, move, actions, alive, alreadyHit);
        }

        private Combatant Attacker(int id, float yaw) =>
            Make(id, Vector3.zero, yaw, phase: AttackPhase.Active, attackId: 1);

        private Combatant Victim(int id, Vector3 position) => Make(id, position, 180f);

        private List<DamageEvent> Collect(params Combatant[] combatants)
        {
            MeleeSystem melee = new MeleeSystem(settings, Physics.defaultPhysicsScene);
            List<DamageEvent> events = new List<DamageEvent>();
            melee.Collect(combatants, events);

            return events;
        }

        private PlayerCombatComponent Combat(int id)
        {
            GameObject go = new GameObject("Combat" + id);
            created.Add(go);
            PlayerCombatComponent combat = go.AddComponent<PlayerCombatComponent>();
            combat.Initialize(id, settings);

            return combat;
        }

        private static List<string> Describe(List<DamageEvent> events)
        {
            List<string> lines = new List<string>();

            foreach (DamageEvent damage in events)
                lines.Add($"{damage.AttackerId}>{damage.VictimId}:{damage.Amount}:{damage.Blocked}");

            return lines;
        }
    }
}
