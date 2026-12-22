using System.Collections.Generic;
using DreamDuelArena.Editor;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>Shurikens and dash on the HUD, and the opponent's health bar.</summary>
    public sealed class ActionHudTests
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

        [Test]
        public void TheDashIsEmptyWhileDashingAndFillsWhileRecharging()
        {
            PlayerMoveState dashing = new PlayerMoveState { DashTicksLeft = 3 };
            PlayerMoveState halfway = new PlayerMoveState
            {
                DashCooldownTicks = (ushort)(settings.DashRechargeTicks / 2),
            };
            PlayerMoveState ready = new PlayerMoveState();

            Assert.That(ActionHudSystem.DashShare(dashing, settings), Is.EqualTo(0f));
            Assert.That(ActionHudSystem.DashShare(halfway, settings), Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(ActionHudSystem.DashShare(ready, settings), Is.EqualTo(1f));
        }

        [Test]
        public void TheHudShowsTheStockAgainstTheMaximum()
        {
            ActionHudComponent hud = NewHud();
            PlayerActionState actions = new PlayerActionState { Shurikens = 2 };

            hud.Show(ActionHudSystem.Create(new PlayerMoveState(), actions, settings));

            Assert.That(hud.DisplayedAmmo, Is.EqualTo($"Сюрикены 2/{settings.ShurikenMaxCount}"));
            Assert.That(hud.DisplayedDash, Is.EqualTo("Рывок готов"));
            Assert.That(hud.DashFillShare, Is.EqualTo(1f));
        }

        [Test]
        public void SpendingTheDashEmptiesTheBarUntilItRecharges()
        {
            ActionHudComponent hud = NewHud();
            hud.Show(new ActionHudSnapshot(3, 3, 1f));

            hud.Show(new ActionHudSnapshot(3, 3, 0f));
            string whileCharging = hud.DisplayedDash;
            hud.Show(new ActionHudSnapshot(3, 3, 0.25f));
            float share = hud.DashFillShare;
            hud.Show(new ActionHudSnapshot(3, 3, 1f));

            Assert.That(whileCharging, Is.EqualTo("Рывок"));
            Assert.That(share, Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(hud.DisplayedDash, Is.EqualTo("Рывок готов"));
        }

        [Test]
        public void ARepeatedTickKeepsTheSameText()
        {
            ActionHudComponent hud = NewHud();
            hud.Show(new ActionHudSnapshot(1, 3, 1f));
            string first = hud.DisplayedAmmo;

            hud.Show(new ActionHudSnapshot(1, 3, 1f));

            Assert.That(hud.DisplayedAmmo, Is.SameAs(first));
        }

        [Test]
        public void TheOpponentBarFollowsTheOpponentsHealth()
        {
            HealthHudComponent bar = HudTools.CreateOpponentHealthHud();
            created.Add(bar.transform.root.gameObject);
            GameObject go = new GameObject("Opponent");
            created.Add(go);
            PlayerCombatComponent opponent = go.AddComponent<PlayerCombatComponent>();
            opponent.Initialize(2, settings);

            bar.Bind(opponent);
            opponent.SetHealth(35);

            Assert.That(bar.IsOpponent, Is.True);
            Assert.That(bar.DisplayedText, Is.EqualTo("35"));
        }

        private ActionHudComponent NewHud()
        {
            ActionHudComponent hud = HudTools.CreateActionHud();
            created.Add(hud.transform.root.gameObject);

            return hud;
        }
    }
}
