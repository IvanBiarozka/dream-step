using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>The shuriken stock and the throw press: start, spending, spacing, gates and replay.</summary>
    public sealed class ShurikenStockTests
    {
        private MotorSettings settings;
        private PlayerActionSystem system;
        private PlayerMoveState move;
        private uint tick;

        [SetUp]
        public void SetUp()
        {
            settings = new MotorSettings();
            system = new PlayerActionSystem(settings);
            move = default;
            tick = 0;
        }

        [Test]
        public void APlayerStartsWithThreeShurikensAndCarriesAtMostThree()
        {
            PlayerActionState state = PlayerActionSystem.Initial(settings);

            Assert.That(state.Shurikens, Is.EqualTo(3));
            Assert.That(settings.ShurikenMaxCount, Is.EqualTo(3));
            Assert.That(settings.ShurikenDamage, Is.EqualTo(10));
        }

        [Test]
        public void TheStartCountNeverExceedsTheMaximum()
        {
            settings.ShurikenStartCount = 5;

            PlayerActionState state = PlayerActionSystem.Initial(settings);

            Assert.That(state.Shurikens, Is.EqualTo(3));
        }

        [Test]
        public void AThrowSpendsOneShurikenAndNumbersTheThrow()
        {
            PlayerActionState state = PlayerActionSystem.Initial(settings);

            Step(ref state, InputButtons.Throw);

            Assert.That(state.Shurikens, Is.EqualTo(2));
            Assert.That(state.ThrowId, Is.EqualTo(1));
        }

        [Test]
        public void ThrowsAreSpacedByTheInterval()
        {
            PlayerActionState state = PlayerActionSystem.Initial(settings);
            Step(ref state, InputButtons.Throw);

            Wait(ref state, settings.ThrowIntervalTicks - 2);
            Step(ref state, InputButtons.Throw);

            Assert.That(state.ThrowId, Is.EqualTo(1), "one tick early");

            Step(ref state, InputButtons.Throw);

            Assert.That(state.ThrowId, Is.EqualTo(2));
        }

        [Test]
        public void WithNoShurikensLeftAThrowDoesNothing()
        {
            PlayerActionState state = PlayerActionSystem.Initial(settings);

            for (int i = 0; i < 3; i++)
            {
                Step(ref state, InputButtons.Throw);
                Wait(ref state, settings.ThrowIntervalTicks);
            }

            Step(ref state, InputButtons.Throw);

            Assert.That(state.Shurikens, Is.EqualTo(0));
            Assert.That(state.ThrowId, Is.EqualTo(3));
        }

        [Test]
        public void ARaisedBlockPreventsAThrow()
        {
            PlayerActionState state = PlayerActionSystem.Initial(settings);
            Step(ref state, InputButtons.None, InputButtons.Block);

            Step(ref state, InputButtons.Throw, InputButtons.Block);

            Assert.That(state.Shurikens, Is.EqualTo(3));
        }

        [Test]
        public void ADashPreventsAThrow()
        {
            PlayerActionState state = PlayerActionSystem.Initial(settings);
            move.DashTicksLeft = 5;

            Step(ref state, InputButtons.Throw);

            Assert.That(state.Shurikens, Is.EqualTo(3));
        }

        [Test]
        public void AReplayedThrowSpendsTheShurikenOnlyOnce()
        {
            PlayerActionState before = PlayerActionSystem.Initial(settings);
            PlayerActionState live = before;
            Step(ref live, InputButtons.Throw);

            // A reconcile restores the snapshot taken before the tick and the same input is played again.
            PlayerActionState replayed = before;
            tick--;
            Step(ref replayed, InputButtons.Throw);

            Assert.That(replayed.Shurikens, Is.EqualTo(live.Shurikens));
            Assert.That(replayed.ThrowId, Is.EqualTo(live.ThrowId));
            Assert.That(replayed.Shurikens, Is.EqualTo(2));
        }

        private void Wait(ref PlayerActionState state, int ticks)
        {
            for (int i = 0; i < ticks; i++)
                Step(ref state, InputButtons.None);
        }

        private void Step(ref PlayerActionState state, InputButtons pressed, InputButtons held = InputButtons.None)
        {
            tick++;
            PlayerInputFrame input = new PlayerInputFrame(
                tick,
                1,
                tick,
                0f,
                0f,
                0f,
                0f,
                held,
                pressed,
                InputButtons.None);
            system.Step(ref state, move, input);
        }
    }
}
