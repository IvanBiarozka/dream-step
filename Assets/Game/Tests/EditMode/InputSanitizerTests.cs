using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    public sealed class InputSanitizerTests
    {
        [Test]
        public void NonFiniteAxesBecomeZero()
        {
            PlayerInputFrame frame = Frame(float.NaN, float.PositiveInfinity, float.NaN, float.NegativeInfinity);

            PlayerInputFrame clean = InputSanitizer.Sanitize(frame);

            Assert.AreEqual(0f, clean.MoveX);
            Assert.AreEqual(0f, clean.MoveY);
            Assert.AreEqual(0f, clean.LookDeltaX);
            Assert.AreEqual(0f, clean.LookDeltaY);
        }

        [Test]
        public void AxesAndLookAreClamped()
        {
            PlayerInputFrame clean = InputSanitizer.Sanitize(Frame(9f, -9f, 1e9f, -1e9f));

            Assert.AreEqual(1f, clean.MoveX);
            Assert.AreEqual(-1f, clean.MoveY);
            Assert.AreEqual(InputSanitizer.MaxLookCountsPerTick, clean.LookDeltaX);
            Assert.AreEqual(-InputSanitizer.MaxLookCountsPerTick, clean.LookDeltaY);
        }

        [Test]
        public void ValidInputPassesThroughUnchanged()
        {
            PlayerInputFrame frame = new PlayerInputFrame(
                7,
                1,
                7,
                0.5f,
                -1f,
                12f,
                -3f,
                InputButtons.Block,
                InputButtons.Jump | InputButtons.Dash,
                InputButtons.None);

            PlayerInputFrame clean = InputSanitizer.Sanitize(frame);

            Assert.AreEqual(0.5f, clean.MoveX);
            Assert.AreEqual(-1f, clean.MoveY);
            Assert.AreEqual(12f, clean.LookDeltaX);
            Assert.AreEqual(InputButtons.Block, clean.Held);
            Assert.AreEqual(InputButtons.Jump | InputButtons.Dash, clean.Pressed);
            Assert.AreEqual(7u, clean.Tick);
        }

        [Test]
        public void UnknownButtonBitsAreDropped()
        {
            PlayerInputFrame frame = new PlayerInputFrame(
                1,
                1,
                1,
                0f,
                0f,
                0f,
                0f,
                (InputButtons)0xFF,
                (InputButtons)0xC1,
                InputButtons.None);

            PlayerInputFrame clean = InputSanitizer.Sanitize(frame);

            Assert.AreEqual((InputButtons)0x3F, clean.Held);
            Assert.AreEqual(InputButtons.Jump, clean.Pressed);
        }

        private static PlayerInputFrame Frame(float moveX, float moveY, float lookX, float lookY) =>
            new PlayerInputFrame(
                1,
                1,
                1,
                moveX,
                moveY,
                lookX,
                lookY,
                InputButtons.None,
                InputButtons.None,
                InputButtons.None);
    }
}
