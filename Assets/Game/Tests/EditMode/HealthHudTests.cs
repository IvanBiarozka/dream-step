using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests.EditMode
{
    public sealed class HealthHudTests
    {
        private GameObject host;
        private int raised;
        private int lastHealth = -1;

        [TearDown]
        public void TearDown()
        {
            if (host != null)
                Object.DestroyImmediate(host);
        }

        [TestCase(100, 100, 1f)]
        [TestCase(50, 100, 0.5f)]
        [TestCase(0, 100, 0f)]
        [TestCase(-5, 100, 0f)]
        [TestCase(150, 100, 1f)]
        [TestCase(10, 0, 0f)]
        public void TheBarFollowsTheShareOfHealth(int health, int max, float expected)
        {
            Assert.That(HealthHudSystem.Share(health, max), Is.EqualTo(expected).Within(1e-5f));
        }

        [Test]
        public void TheBarTurnsRedWhenHealthIsLow()
        {
            Assert.That(HealthHudSystem.BarColor(1f), Is.EqualTo(HealthHudSystem.FullColor));
            Assert.That(HealthHudSystem.BarColor(HealthHudSystem.LowHealthShare), Is.EqualTo(HealthHudSystem.LowColor));
            Assert.That(HealthHudSystem.BarColor(0f), Is.EqualTo(HealthHudSystem.LowColor));
        }

        [Test]
        public void CombatRaisesAnEventOnlyWhenHealthChanges()
        {
            PlayerCombatComponent combat = NewCombat();
            combat.HealthChanged += OnHealthChanged;

            combat.ApplyDamage(20);
            combat.SetHealth(80);
            combat.SetHealth(60);

            Assert.That(raised, Is.EqualTo(2));
            Assert.That(lastHealth, Is.EqualTo(60));
        }

        private void OnHealthChanged(int health, int max)
        {
            raised++;
            lastHealth = health;
        }

        private PlayerCombatComponent NewCombat()
        {
            host = new GameObject("Combat");
            PlayerCombatComponent combat = host.AddComponent<PlayerCombatComponent>();
            combat.Initialize(1, new MotorSettings());

            return combat;
        }
    }
}
