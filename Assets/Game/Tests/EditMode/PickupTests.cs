using System.Collections.Generic;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Pickups;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>Medkits and shuriken points: touch, need, caps, partial pickup, ties, death and round reset.</summary>
    public sealed class PickupTests
    {
        private static readonly Vector3 Item = new Vector3(0f, 0.5f, 0f);
        private static readonly Vector3 OnItem = new Vector3(0f, 0.03f, 0f);

        private readonly List<PickupState> pickups = new List<PickupState>();
        private readonly List<PickupTaker> takers = new List<PickupTaker>();
        private readonly List<PickupEvent> taken = new List<PickupEvent>();
        private MotorSettings settings;
        private PickupSystem system;

        [SetUp]
        public void SetUp()
        {
            settings = new MotorSettings();
            system = new PickupSystem(settings);
            pickups.Clear();
            takers.Clear();
            taken.Clear();
        }

        [Test]
        public void AMedkitRestoresFortyHealth()
        {
            pickups.Add(Medkit());
            takers.Add(Player(1, OnItem, 50, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(takers[0].Health, Is.EqualTo(90));
            Assert.That(taken[0].Amount, Is.EqualTo(40));
            Assert.That(pickups[0].Remaining, Is.EqualTo(0));
        }

        [Test]
        public void AMedkitNeverHealsAboveTheMaximumAndIsUsedUp()
        {
            pickups.Add(Medkit());
            takers.Add(Player(1, OnItem, 80, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(takers[0].Health, Is.EqualTo(100));
            Assert.That(pickups[0].Remaining, Is.EqualTo(0));
        }

        [Test]
        public void EachMedkitRestoresTheAmountSetOnIt()
        {
            pickups.Add(Medkit(25));
            takers.Add(Player(1, OnItem, 50, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(takers[0].Health, Is.EqualTo(75));
        }

        [Test]
        public void AtFullHealthTheMedkitStaysOnTheMap()
        {
            pickups.Add(Medkit());
            takers.Add(Player(1, OnItem, 100, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(taken, Is.Empty);
            Assert.That(pickups[0].Remaining, Is.EqualTo(1));
        }

        [Test]
        public void WithOneFreeSlotOneShurikenIsTakenAndTheOtherStays()
        {
            pickups.Add(Shurikens());
            takers.Add(Player(1, OnItem, 100, 2));

            system.Resolve(pickups, takers, taken);

            Assert.That(takers[0].Shurikens, Is.EqualTo(3));
            Assert.That(taken[0].Amount, Is.EqualTo(1));
            Assert.That(pickups[0].Remaining, Is.EqualTo(1));
        }

        [Test]
        public void WithAFullStockTheShurikensStayOnTheMap()
        {
            pickups.Add(Shurikens());
            takers.Add(Player(1, OnItem, 100, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(taken, Is.Empty);
            Assert.That(pickups[0].Remaining, Is.EqualTo(2));
        }

        [Test]
        public void AnEmptyStockTakesBothShurikens()
        {
            pickups.Add(Shurikens());
            takers.Add(Player(1, OnItem, 100, 0));

            system.Resolve(pickups, takers, taken);

            Assert.That(takers[0].Shurikens, Is.EqualTo(2));
            Assert.That(pickups[0].Remaining, Is.EqualTo(0));
        }

        [Test]
        public void AnItemOutOfReachIsNotTaken()
        {
            pickups.Add(Medkit());
            takers.Add(Player(1, new Vector3(2f, 0.03f, 0f), 50, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(taken, Is.Empty);
        }

        [Test]
        public void AnItemFarBelowAJumpingPlayerIsNotTaken()
        {
            pickups.Add(Medkit());
            takers.Add(Player(1, new Vector3(0f, 2f, 0f), 50, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(taken, Is.Empty);
        }

        [Test]
        public void ADeadPlayerTakesNothing()
        {
            pickups.Add(Medkit());
            takers.Add(Player(1, OnItem, 0, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(taken, Is.Empty);
            Assert.That(pickups[0].Remaining, Is.EqualTo(1));
        }

        [Test]
        public void APlayerKilledThisTickDoesNotReachTheMedkit()
        {
            GameObject go = new GameObject("Victim");
            PlayerCombatComponent victim = go.AddComponent<PlayerCombatComponent>();
            victim.Initialize(2, settings);
            victim.ApplyDamage(80);
            List<DamageEvent> hits = new List<DamageEvent> { new DamageEvent(1, 2, 1, 20, false) };
            pickups.Add(Medkit());

            // The server order: damage of the tick first, then the pickups of the survivors.
            DamageSystem.Resolve(hits, new List<PlayerCombatComponent> { victim });
            takers.Add(Player(2, OnItem, victim.Health, 3));
            system.Resolve(pickups, takers, taken);
            Object.DestroyImmediate(go);

            Assert.That(taken, Is.Empty);
            Assert.That(pickups[0].Remaining, Is.EqualTo(1));
        }

        [Test]
        public void OfTwoPlayersTouchingOneMedkitTheNearerTakesIt()
        {
            pickups.Add(Medkit());
            takers.Add(Player(1, new Vector3(0.5f, 0.03f, 0f), 50, 3));
            takers.Add(Player(2, new Vector3(0.2f, 0.03f, 0f), 50, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(taken.Count, Is.EqualTo(1));
            Assert.That(taken[0].TakerId, Is.EqualTo(2));
        }

        [Test]
        public void AtEqualDistanceTheLowerIdTakesTheMedkitWhateverTheOrder()
        {
            pickups.Add(Medkit());
            takers.Add(Player(7, new Vector3(0.3f, 0.03f, 0f), 50, 3));
            takers.Add(Player(4, new Vector3(-0.3f, 0.03f, 0f), 50, 3));

            system.Resolve(pickups, takers, taken);

            Assert.That(taken[0].TakerId, Is.EqualTo(4));
        }

        [Test]
        public void TwoPlayersEachWithOneFreeSlotShareAShurikenPoint()
        {
            pickups.Add(Shurikens());
            takers.Add(Player(1, new Vector3(0.4f, 0.03f, 0f), 100, 2));
            takers.Add(Player(2, new Vector3(0.1f, 0.03f, 0f), 100, 2));

            system.Resolve(pickups, takers, taken);

            Assert.That(takers[0].Shurikens, Is.EqualTo(3));
            Assert.That(takers[1].Shurikens, Is.EqualTo(3));
            Assert.That(taken[0].TakerId, Is.EqualTo(2), "the nearer one first");
            Assert.That(pickups[0].Remaining, Is.EqualTo(0));
        }

        [Test]
        public void ATakenItemComesBackOnlyOnANewRound()
        {
            pickups.Add(Medkit());
            takers.Add(Player(1, OnItem, 20, 3));
            system.Resolve(pickups, takers, taken);

            system.Resolve(pickups, takers, taken);
            int remainingInTheRound = pickups[0].Remaining;
            PickupSystem.ResetRound(pickups);

            Assert.That(remainingInTheRound, Is.EqualTo(0));
            Assert.That(pickups[0].Remaining, Is.EqualTo(1));
            Assert.That(takers[0].Health, Is.EqualTo(60), "one medkit, once");
        }

        private static PickupState Medkit(int healAmount = 40) =>
            new PickupState(PickupKind.Medkit, Item, 1, 1, healAmount);

        private static PickupState Shurikens() => new PickupState(PickupKind.Shurikens, Item, 2, 2);

        private PickupTaker Player(int id, Vector3 position, int health, int shurikens) =>
            new PickupTaker(
                id,
                position,
                health > 0,
                health,
                settings.MaxHealth,
                shurikens,
                settings.ShurikenMaxCount);
    }
}
