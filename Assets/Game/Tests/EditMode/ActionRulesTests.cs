using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>The whole rule table of GDD sections 3-5: which action may start in which state.</summary>
    public sealed class ActionRulesTests
    {
        public enum Situation
        {
            Ground,
            Air,
            Slide,
            WallRun,
            Dash,
            Blocking,
            Swinging,
            Recovering,
            SwingCooldown,
        }

        [TestCase(Situation.Ground, ActionKind.Attack, true)]
        [TestCase(Situation.Air, ActionKind.Attack, true)]
        [TestCase(Situation.Slide, ActionKind.Attack, true)]
        [TestCase(Situation.WallRun, ActionKind.Attack, true)]
        [TestCase(Situation.Dash, ActionKind.Attack, false)]
        [TestCase(Situation.Blocking, ActionKind.Attack, false)]
        [TestCase(Situation.Swinging, ActionKind.Attack, false)]
        [TestCase(Situation.SwingCooldown, ActionKind.Attack, false)]
        [TestCase(Situation.Ground, ActionKind.Throw, true)]
        [TestCase(Situation.Air, ActionKind.Throw, true)]
        [TestCase(Situation.Slide, ActionKind.Throw, true)]
        [TestCase(Situation.WallRun, ActionKind.Throw, true)]
        [TestCase(Situation.Swinging, ActionKind.Throw, false)]
        [TestCase(Situation.Recovering, ActionKind.Throw, true)]
        [TestCase(Situation.Dash, ActionKind.Throw, false)]
        [TestCase(Situation.Blocking, ActionKind.Throw, false)]
        [TestCase(Situation.Ground, ActionKind.Block, true)]
        [TestCase(Situation.Air, ActionKind.Block, true)]
        [TestCase(Situation.Slide, ActionKind.Block, true)]
        [TestCase(Situation.WallRun, ActionKind.Block, false)]
        [TestCase(Situation.Dash, ActionKind.Block, false)]
        [TestCase(Situation.Swinging, ActionKind.Block, false)]
        [TestCase(Situation.SwingCooldown, ActionKind.Block, true)]
        [TestCase(Situation.Ground, ActionKind.Dash, true)]
        [TestCase(Situation.Air, ActionKind.Dash, true)]
        [TestCase(Situation.Slide, ActionKind.Dash, true)]
        [TestCase(Situation.WallRun, ActionKind.Dash, false)]
        [TestCase(Situation.Blocking, ActionKind.Dash, false)]
        [TestCase(Situation.Swinging, ActionKind.Dash, false)]
        [TestCase(Situation.Ground, ActionKind.Slide, true)]
        [TestCase(Situation.Blocking, ActionKind.Slide, false)]
        [TestCase(Situation.Air, ActionKind.WallRun, true)]
        [TestCase(Situation.Blocking, ActionKind.WallRun, false)]
        public void TableAnswersEverySituation(Situation situation, ActionKind action, bool expected)
        {
            Build(situation, out PlayerMoveState move, out PlayerActionState actions);

            Assert.AreEqual(expected, ActionRules.CanStart(action, move, actions));
        }

        private static void Build(Situation situation, out PlayerMoveState move, out PlayerActionState actions)
        {
            move = default;
            actions = default;

            switch (situation)
            {
                case Situation.Ground:
                    move.Grounded = true;
                    break;
                case Situation.Slide:
                    move.Grounded = true;
                    move.IsLow = true;
                    move.SlideTicksLeft = 20;
                    break;
                case Situation.WallRun:
                    move.IsWallRunning = true;
                    break;
                case Situation.Dash:
                    move.DashTicksLeft = 5;
                    break;
                case Situation.Blocking:
                    actions.IsBlocking = true;
                    break;
                case Situation.Swinging:
                    actions.AttackPhase = AttackPhase.Active;
                    actions.AttackPhaseTicksLeft = 3;
                    break;
                case Situation.Recovering:
                    actions.AttackPhase = AttackPhase.Recovery;
                    actions.AttackPhaseTicksLeft = 10;
                    break;
                case Situation.SwingCooldown:
                    actions.AttackCooldownTicks = 10;
                    break;
            }
        }
    }
}
