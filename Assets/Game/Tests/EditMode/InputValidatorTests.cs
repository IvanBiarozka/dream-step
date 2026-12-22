using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Server;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    public sealed class InputValidatorTests
    {
        private const uint Epoch = 1;
        private const uint ServerTick = 1000;

        [Test]
        public void HonestInputIsAcceptedInOrder()
        {
            ConnectionState state = default;

            Assert.IsTrue(InputValidator.TryAccept(Frame(1000), ServerTick, Epoch, ref state));
            Assert.IsTrue(InputValidator.TryAccept(Frame(1001), ServerTick, Epoch, ref state));
            Assert.AreEqual(0, state.RejectedTotal);
            Assert.AreEqual(1001u, state.LastSequence);
        }

        [Test]
        public void WrongEpochIsRejected()
        {
            ConnectionState state = default;

            Assert.IsFalse(InputValidator.TryAccept(Frame(1000, epoch: 2), ServerTick, Epoch, ref state));
            Assert.AreEqual(InputRejection.BadEpoch, state.LastRejection);
        }

        [TestCase(float.NaN, 0f)]
        [TestCase(float.PositiveInfinity, 0f)]
        [TestCase(5f, 0f)]
        [TestCase(0f, -5f)]
        public void BadMoveAxesAreRejected(float moveX, float moveY)
        {
            ConnectionState state = default;

            PlayerInputFrame frame = Frame(1000, moveX: moveX, moveY: moveY);

            Assert.IsFalse(InputValidator.TryAccept(frame, ServerTick, Epoch, ref state));
            Assert.AreEqual(InputRejection.OutOfRange, state.LastRejection);
        }

        [TestCase(float.NaN)]
        [TestCase(1e9f)]
        [TestCase(-1e9f)]
        public void BadLookIsRejected(float look)
        {
            ConnectionState state = default;

            Assert.IsFalse(InputValidator.TryAccept(Frame(1000, lookX: look), ServerTick, Epoch, ref state));
            Assert.AreEqual(InputRejection.OutOfRange, state.LastRejection);
        }

        [Test]
        public void UnknownButtonBitsAreRejected()
        {
            ConnectionState state = default;

            PlayerInputFrame frame = Frame(1000, pressed: (InputButtons)0x80);

            Assert.IsFalse(InputValidator.TryAccept(frame, ServerTick, Epoch, ref state));
            Assert.AreEqual(InputRejection.UnknownButtons, state.LastRejection);
        }

        [Test]
        public void TickFromTheFutureIsRejected()
        {
            ConnectionState state = default;
            InputValidator.TryAccept(Frame(1000), ServerTick, Epoch, ref state);
            uint tick = 1000 + InputValidator.MaxTicksAhead + 1;

            Assert.IsFalse(InputValidator.TryAccept(Frame(tick), ServerTick, Epoch, ref state));
            Assert.AreEqual(InputRejection.TickTooFarAhead, state.LastRejection);
        }

        [Test]
        public void TickThatIsTooOldIsRejected()
        {
            ConnectionState state = default;
            InputValidator.TryAccept(Frame(1000), ServerTick, Epoch, ref state);
            uint tick = 1000 - InputValidator.MaxTicksBehind - 1;

            Assert.IsFalse(InputValidator.TryAccept(Frame(tick), ServerTick, Epoch, ref state));
            Assert.AreEqual(InputRejection.TickTooOld, state.LastRejection);
        }

        [Test]
        public void AClientWhoseCounterStartedEarlierIsNotPunishedForIt()
        {
            ConnectionState state = default;

            for (uint i = 0; i < 300; i++)
                Assert.IsTrue(InputValidator.TryAccept(Frame(10 + i), 173 + i, Epoch, ref state));

            Assert.AreEqual(0, state.RejectedTotal);
        }

        [Test]
        public void SpeedingUpTheTickCounterIsRejectedOnceTheDriftIsTooBig()
        {
            ConnectionState state = default;
            uint serverTick = ServerTick;
            int rejectedAt = -1;

            for (int i = 0; i < 400 && rejectedAt < 0; i++)
            {
                serverTick++;

                if (!InputValidator.TryAccept(Frame(1000 + (uint)(i * 2)), serverTick, Epoch, ref state))
                    rejectedAt = i;
            }

            Assert.Greater(rejectedAt, 0);
            Assert.AreEqual(InputRejection.TickTooFarAhead, state.LastRejection);
        }

        [Test]
        public void ForgettingTheBaselineLetsAClientBackFromAPauseResumeWithOldTicks()
        {
            ConnectionState state = default;
            InputValidator.TryAccept(Frame(1000), ServerTick, Epoch, ref state);
            uint laterServerTick = ServerTick + 300;

            Assert.IsFalse(InputValidator.TryAccept(Frame(1001), laterServerTick, Epoch, ref state));

            state.HasBaseline = false;

            Assert.IsTrue(InputValidator.TryAccept(Frame(1002), laterServerTick, Epoch, ref state));
        }

        [Test]
        public void SequenceGoingBackwardsOrRepeatedIsRejected()
        {
            ConnectionState state = default;
            InputValidator.TryAccept(Frame(1005), ServerTick, Epoch, ref state);

            Assert.IsFalse(InputValidator.TryAccept(Frame(1005), ServerTick, Epoch, ref state));
            Assert.IsFalse(InputValidator.TryAccept(Frame(1004), ServerTick, Epoch, ref state));
            Assert.AreEqual(InputRejection.SequenceNotIncreasing, state.LastRejection);
            Assert.IsTrue(InputValidator.TryAccept(Frame(1006), ServerTick, Epoch, ref state));
        }

        [Test]
        public void ARejectedFrameDoesNotAdvanceTheSequence()
        {
            ConnectionState state = default;
            InputValidator.TryAccept(Frame(1000), ServerTick, Epoch, ref state);

            InputValidator.TryAccept(Frame(1001, moveX: float.NaN), ServerTick, Epoch, ref state);

            Assert.AreEqual(1000u, state.LastSequence);
            Assert.IsTrue(InputValidator.TryAccept(Frame(1001), ServerTick, Epoch, ref state));
        }

        [Test]
        public void PressingTooManyButtonsInAWindowIsRejected()
        {
            ConnectionState state = default;
            InputButtons all = InputSanitizer.AllButtons;
            int accepted = 0;

            for (uint i = 0; i < InputValidator.EdgeWindowTicks; i++)
            {
                if (InputValidator.TryAccept(Frame(1000 + i, pressed: all), ServerTick + i, Epoch, ref state))
                    accepted++;
            }

            Assert.Less(accepted, InputValidator.EdgeWindowTicks);
            Assert.AreEqual(InputRejection.EdgeRateExceeded, state.LastRejection);
        }

        [Test]
        public void ARealisticPressRateIsNeverRejected()
        {
            ConnectionState state = default;

            for (uint i = 0; i < 600; i++)
            {
                InputButtons pressed = i % 6 == 0 ? InputButtons.Jump | InputButtons.Attack : InputButtons.None;

                PlayerInputFrame frame = Frame(1000 + i, pressed: pressed);

                Assert.IsTrue(InputValidator.TryAccept(frame, ServerTick + i, Epoch, ref state));
            }
        }

        [Test]
        public void KeepingOnSendingGarbageAsksForADisconnect()
        {
            ConnectionState state = default;

            for (int i = 0; i < InputValidator.DisconnectAfterRejects; i++)
            {
                Assert.IsFalse(state.ShouldDisconnect);
                InputValidator.TryAccept(Frame(1000, moveX: float.NaN), ServerTick, Epoch, ref state);
            }

            Assert.IsTrue(state.ShouldDisconnect);
        }

        [Test]
        public void AValidFrameClearsTheRunOfRejections()
        {
            ConnectionState state = default;
            InputValidator.TryAccept(Frame(1000, moveX: float.NaN), ServerTick, Epoch, ref state);
            InputValidator.TryAccept(Frame(1000, moveX: float.NaN), ServerTick, Epoch, ref state);

            InputValidator.TryAccept(Frame(1000), ServerTick, Epoch, ref state);

            Assert.AreEqual(0, state.ConsecutiveRejects);
            Assert.AreEqual(2, state.RejectedTotal);
        }

        private static PlayerInputFrame Frame(
            uint tick,
            uint epoch = Epoch,
            float moveX = 0f,
            float moveY = 0f,
            float lookX = 0f,
            InputButtons pressed = InputButtons.None) => new PlayerInputFrame(
                tick,
                epoch,
                tick,
                moveX,
                moveY,
                lookX,
                0f,
                InputButtons.None,
                pressed,
                InputButtons.None);
    }
}
