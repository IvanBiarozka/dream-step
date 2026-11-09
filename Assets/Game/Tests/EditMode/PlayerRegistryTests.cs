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
            foreach (var input in UnityEngine.Object.FindObjectsByType<PlayerInputComponent>())
                UnityEngine.Object.DestroyImmediate(input.gameObject);
        }

        [Test]
        public void RepeatedSpawnAndDespawnLeavesNoRegistrationsOrObjects()
        {
            var registry = new PlayerRegistry();
            using var factory = new PlayerEntityFactory(registry);
            for (int i = 0; i < 100; i++)
            {
                var a = factory.Spawn(template, new EntityId(1), false);
                var b = factory.Spawn(template, new EntityId(2), false);
                Assert.That(registry.Count, Is.EqualTo(2));
                a.Dispose();
                b.Dispose();
                b.Dispose();
                Assert.That(registry.Count, Is.Zero);
            }
            Assert.That(UnityEngine.Object.FindObjectsByType<PlayerInputComponent>().Length, Is.EqualTo(1)); // template only
        }

        [Test]
        public void DuplicateIdAndThirdPlayerAreRejectedWithoutLeavingObjects()
        {
            var registry = new PlayerRegistry();
            using var factory = new PlayerEntityFactory(registry);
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
            var registry = new PlayerRegistry();
            var first = template.GetComponent<PlayerInputComponent>();
            var second = UnityEngine.Object.Instantiate(template).GetComponent<PlayerInputComponent>();
            var third = UnityEngine.Object.Instantiate(template).GetComponent<PlayerInputComponent>();
            using var local = registry.Register(new PlayerEntity(new EntityId(1), true, first));
            Assert.Throws<InvalidOperationException>(() => registry.Register(new PlayerEntity(new EntityId(2), true, second)));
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
            var registry = new PlayerRegistry();
            var factory = new PlayerEntityFactory(registry);
            factory.Spawn(template, new EntityId(1), false);
            factory.Spawn(template, new EntityId(2), false);
            factory.Dispose();
            Assert.That(registry.Count, Is.Zero);
            Assert.Throws<ObjectDisposedException>(() => factory.Spawn(template, new EntityId(1), false));
        }

        [Test]
        public void ConsumeWithoutLocalPlayerReturnsAnEmptyCommand()
        {
            var system = new InputCollectSystem(new PlayerRegistry());
            var frame = system.Consume(7, 2);
            Assert.That(frame.Tick, Is.EqualTo(7u));
            Assert.That(frame.Epoch, Is.EqualTo(2u));
            Assert.That(frame.Held | frame.Pressed | frame.Released, Is.EqualTo(InputButtons.None));
            Assert.DoesNotThrow(() => system.TickFrame(0.016f));
        }

        [Test]
        public void SpawningWithoutInputComponentIsRejected()
        {
            var registry = new PlayerRegistry();
            using var factory = new PlayerEntityFactory(registry);
            var bare = new GameObject("Bare");
            try
            {
                Assert.Throws<InvalidOperationException>(() => factory.Spawn(bare, new EntityId(1), false));
                Assert.That(registry.Count, Is.Zero);
            }
            finally { UnityEngine.Object.DestroyImmediate(bare); }
        }
    }
}
