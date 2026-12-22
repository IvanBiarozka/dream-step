using DreamDuelArena.Editor;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests.EditMode
{
    public sealed class HealthHudBindingTests
    {
        private readonly System.Collections.Generic.List<GameObject> created =
            new System.Collections.Generic.List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in created)
                Object.DestroyImmediate(go);

            created.Clear();
        }

        [Test]
        public void TheHudShowsFullHealthWhenBoundAndFollowsDamage()
        {
            HealthHudComponent hud = NewHud();
            PlayerCombatComponent combat = NewCombat();

            hud.Bind(combat);

            Assert.That(hud.DisplayedText, Is.EqualTo("100"));
            Assert.That(hud.FillShare, Is.EqualTo(1f));

            combat.ApplyDamage(20);
            combat.ApplyDamage(20);

            Assert.That(hud.DisplayedText, Is.EqualTo("60"));
            Assert.That(hud.FillShare, Is.EqualTo(0.6f).Within(1e-5f));
        }

        [Test]
        public void TheHudShowsClientHealthPublishedByTheServer()
        {
            HealthHudComponent hud = NewHud();
            PlayerCombatComponent combat = NewCombat();
            hud.Bind(combat);

            combat.SetHealth(20);

            Assert.That(hud.DisplayedText, Is.EqualTo("20"));
            Assert.That(hud.FillShare, Is.EqualTo(0.2f).Within(1e-5f));
        }

        [Test]
        public void BindingAnotherPlayerStopsFollowingTheFirst()
        {
            HealthHudComponent hud = NewHud();
            PlayerCombatComponent first = NewCombat();
            PlayerCombatComponent second = NewCombat();

            hud.Bind(first);
            hud.Bind(second);
            first.ApplyDamage(40);

            Assert.That(hud.DisplayedText, Is.EqualTo("100"));

            second.ApplyDamage(40);

            Assert.That(hud.DisplayedText, Is.EqualTo("60"));
        }

        private HealthHudComponent NewHud()
        {
            HealthHudComponent hud = HudTools.CreateHealthHud();
            created.Add(hud.transform.root.gameObject);

            return hud;
        }

        private PlayerCombatComponent NewCombat()
        {
            GameObject go = new GameObject("Combat");
            created.Add(go);
            PlayerCombatComponent combat = go.AddComponent<PlayerCombatComponent>();
            combat.Initialize(1, new MotorSettings());

            return combat;
        }
    }
}
