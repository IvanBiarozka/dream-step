using System;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Tests
{
    public sealed class PlayerRegistryTests
    {
        private GameObject template;

        [SetUp]
        public void CreateTemplate()
        {
            template = new GameObject("PlayerTemplate");
            template.AddComponent<PlayerInputComponent>();
        }

        [TearDown]
        public void DestroyObjects()
        {
            foreach (PlayerInputComponent input in UnityEngine.Object.FindObjectsByType<PlayerInputComponent>())
                UnityEngine.Object.DestroyImmediate(input.gameObject);
        }

        [Test]
        public void RepeatedSpawnAndDespawnLeavesNoRegistrationsOrObjects()
        {
            PlayerRegistry registry = new PlayerRegistry();
            using PlayerEntityFactory factory = new PlayerEntityFactory(registry);

            for (int i = 0; i < 100; i++)
            {
                PlayerEntityFactory.SpawnedPlayer a = factory.Spawn(template, new EntityId(1), false);
                PlayerEntityFactory.SpawnedPlayer b = factory.Spawn(template, new EntityId(2), false);

                Assert.That(registry.Count, Is.EqualTo(2));

                a.Dispose();
                b.Dispose();
                b.Dispose();

                Assert.That(registry.Count, Is.Zero);
            }

            int objectCount = UnityEngine.Object.FindObjectsByType<PlayerInputComponent>().Length;

            Assert.That(objectCount, Is.EqualTo(1)); // template only
        }

        [Test]
        public void DuplicateIdAndThirdPlayerAreRejectedWithoutLeavingObjects()
        {
            PlayerRegistry registry = new PlayerRegistry();
            using PlayerEntityFactory factory = new PlayerEntityFactory(registry);

            factory.Spawn(template, new EntityId(1), false);

            Assert.Throws<InvalidOperationException>(() => factory.Spawn(template, new EntityId(1), false));

            factory.Spawn(template, new EntityId(2), false);

            Assert.Throws<InvalidOperationException>(() => factory.Spawn(template, new EntityId(3), false));
            Assert.That(registry.Count, Is.EqualTo(2));

            // template + two players
            Assert.That(UnityEngine.Object.FindObjectsByType<PlayerInputComponent>().Length, Is.EqualTo(3));
        }

        [Test]
        public void OnlyOneLocalPlayerIsAllowedAndRegistrationOrderIsStable()
        {
            PlayerRegistry registry = new PlayerRegistry();
            PlayerInputComponent first = template.GetComponent<PlayerInputComponent>();
            PlayerInputComponent second = UnityEngine.Object.Instantiate(template).GetComponent<PlayerInputComponent>();
            PlayerInputComponent third = UnityEngine.Object.Instantiate(template).GetComponent<PlayerInputComponent>();
            using IDisposable local = registry.Register(new PlayerEntity(new EntityId(1), true, first));

            Assert.Throws<InvalidOperationException>(
                () => registry.Register(new PlayerEntity(new EntityId(2), true, second)));

            registry.Register(new PlayerEntity(new EntityId(2), false, second));
            local.Dispose();

            Assert.That(registry.Count, Is.EqualTo(1));
            Assert.That(registry[0].Id.Value, Is.EqualTo(2));
            Assert.That(registry.TryGetLocal(out _), Is.False);

            registry.Register(new PlayerEntity(new EntityId(3), true, third));

            Assert.That(registry[1].Id.Value, Is.EqualTo(3));
        }

        [Test]
        public void DisposingTheFactoryRemovesEveryPlayer()
        {
            PlayerRegistry registry = new PlayerRegistry();
            PlayerEntityFactory factory = new PlayerEntityFactory(registry);

            factory.Spawn(template, new EntityId(1), false);
            factory.Spawn(template, new EntityId(2), false);
            factory.Dispose();

            Assert.That(registry.Count, Is.Zero);
            Assert.Throws<ObjectDisposedException>(() => factory.Spawn(template, new EntityId(1), false));
        }

        [Test]
        public void ConsumeWithoutLocalPlayerReturnsAnEmptyCommand()
        {
            InputCollectSystem system = new InputCollectSystem(new PlayerRegistry());

            PlayerInputFrame frame = system.Consume(7, 2);

            Assert.That(frame.Tick, Is.EqualTo(7u));
            Assert.That(frame.Epoch, Is.EqualTo(2u));
            Assert.That(frame.Held | frame.Pressed | frame.Released, Is.EqualTo(InputButtons.None));
            Assert.DoesNotThrow(() => system.TickFrame(0.016f));
        }

        [Test]
        public void SpawningWithoutInputComponentIsRejected()
        {
            PlayerRegistry registry = new PlayerRegistry();
            using PlayerEntityFactory factory = new PlayerEntityFactory(registry);
            GameObject bare = new GameObject("Bare");

            try
            {
                Assert.Throws<InvalidOperationException>(() => factory.Spawn(bare, new EntityId(1), false));
                Assert.That(registry.Count, Is.Zero);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(bare);
            }
        }
    }
}
