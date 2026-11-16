using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;

namespace DreamDuelArena.Tests
{
    public sealed class InputBufferTests
    {
        private const long TickMicroseconds = 16667;
        private const long ReleaseDelayMicroseconds = 20000;
        private const long FirstPressMicroseconds = 100000;
        private const long PressSpacingMicroseconds = 250000;
        private const long SimulationEndMicroseconds = 1800000;
        private const long SimulationStepMicroseconds = 100;
        private const long MicrosecondsPerSecond = 1000000;
        private const int ClickCount = 5;

        [Test]
        public void ShortJumpBetweenTicksReachesExactlyOneCommand()
        {
            InputBuffer buffer = new InputBuffer();

            buffer.Press(InputButtons.Jump);
            buffer.Release(InputButtons.Jump);
            PlayerInputFrame first = buffer.Consume(1, 1);
            PlayerInputFrame second = buffer.Consume(2, 1);

            Assert.That(first.WasPressed(InputButtons.Jump), Is.True);
            Assert.That(first.WasReleased(InputButtons.Jump), Is.True);
            Assert.That(first.IsHeld(InputButtons.Jump), Is.False);
            Assert.That(second.Pressed, Is.EqualTo(InputButtons.None));
            Assert.That(second.Released, Is.EqualTo(InputButtons.None));
        }

        [Test]
        public void HeldBlockStaysHeldAndItsReleaseEdgeIsDeliveredOnce()
        {
            InputBuffer buffer = new InputBuffer();

            buffer.Press(InputButtons.Block);

            Assert.That(buffer.Consume(1, 1).IsHeld(InputButtons.Block), Is.True);
            Assert.That(buffer.Consume(2, 1).IsHeld(InputButtons.Block), Is.True);

            buffer.Release(InputButtons.Block);
            PlayerInputFrame released = buffer.Consume(3, 1);

            Assert.That(released.WasReleased(InputButtons.Block), Is.True);
            Assert.That(released.IsHeld(InputButtons.Block), Is.False);
            Assert.That(buffer.Consume(4, 1).Released, Is.EqualTo(InputButtons.None));
        }

        [Test]
        public void RepeatedPressWhileHeldDoesNotCreateAnotherEdge()
        {
            InputBuffer buffer = new InputBuffer();

            buffer.Press(InputButtons.Attack);
            buffer.Press(InputButtons.Attack);

            Assert.That(buffer.Consume(1, 1).WasPressed(InputButtons.Attack), Is.True);
            Assert.That(buffer.Consume(2, 1).WasPressed(InputButtons.Attack), Is.False);
        }

        [Test]
        public void MouseDeltaIsConsumedOnce()
        {
            InputBuffer buffer = new InputBuffer();

            buffer.AddLook(3f, -2f);
            buffer.AddLook(1f, 1f);
            PlayerInputFrame first = buffer.Consume(1, 1);
            PlayerInputFrame second = buffer.Consume(2, 1);

            Assert.That(first.LookDeltaX, Is.EqualTo(4f));
            Assert.That(first.LookDeltaY, Is.EqualTo(-1f));
            Assert.That(second.LookDeltaX, Is.Zero);
            Assert.That(second.LookDeltaY, Is.Zero);
        }

        [Test]
        public void ClickQueueIsBoundedAndDrainsOnePressPerTick()
        {
            InputBuffer buffer = new InputBuffer();
            int pressedTicks = 0;

            for (int i = 0; i < 10; i++)
            {
                buffer.Press(InputButtons.Attack);
                buffer.Release(InputButtons.Attack);
            }

            for (uint tick = 1; tick <= 10; tick++)
            {
                if (buffer.Consume(tick, 1).WasPressed(InputButtons.Attack))
                    pressedTicks++;
            }

            Assert.That(pressedTicks, Is.EqualTo(InputBuffer.MaxQueuedPresses));
        }

        [Test]
        public void DisabledContextDropsEdgesAndReportsNeutralCommands()
        {
            InputBuffer buffer = new InputBuffer();

            buffer.Press(InputButtons.Jump);
            buffer.AddLook(5f, 5f);
            buffer.SetMove(1f, 0f);
            buffer.RequestContext(InputContext.Disabled);
            PlayerInputFrame disabled = buffer.Consume(1, 1);

            Assert.That(disabled.Held | disabled.Pressed | disabled.Released, Is.EqualTo(InputButtons.None));
            Assert.That(disabled.MoveX, Is.Zero);
            Assert.That(disabled.LookDeltaX, Is.Zero);

            buffer.Press(InputButtons.Dash); // pressed while disabled: no edge
            buffer.RequestContext(InputContext.Gameplay);
            PlayerInputFrame enabled = buffer.Consume(2, 1);

            Assert.That(enabled.Pressed, Is.EqualTo(InputButtons.None));
            Assert.That(enabled.IsHeld(InputButtons.Dash), Is.True);
            Assert.That(enabled.MoveX, Is.EqualTo(1f));
        }

        [Test]
        public void ContextChangeWaitsForTheDefinedApplyPoint()
        {
            InputBuffer buffer = new InputBuffer();

            buffer.RequestContext(InputContext.Disabled);

            Assert.That(buffer.IsEnabled, Is.True);
            Assert.That(buffer.ApplyContext(), Is.True);
            Assert.That(buffer.IsEnabled, Is.False);
            Assert.That(buffer.ApplyContext(), Is.False);
        }

        [Test]
        public void InvalidInputIsIgnoredAndMoveIsClampedToUnitLength()
        {
            InputBuffer buffer = new InputBuffer();

            buffer.SetMove(float.NaN, 1f);
            buffer.AddLook(float.PositiveInfinity, 0f);
            PlayerInputFrame invalid = buffer.Consume(1, 1);

            Assert.That(invalid.MoveX, Is.Zero);
            Assert.That(invalid.MoveY, Is.Zero);
            Assert.That(invalid.LookDeltaX, Is.Zero);

            buffer.SetMove(3f, 4f);
            PlayerInputFrame frame = buffer.Consume(2, 1);

            Assert.That(frame.MoveX * frame.MoveX + frame.MoveY * frame.MoveY, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void SequenceIncreasesAndFramesCarryTickAndEpoch()
        {
            InputBuffer buffer = new InputBuffer();

            PlayerInputFrame a = buffer.Consume(10, 3);
            PlayerInputFrame b = buffer.Consume(11, 3);

            Assert.That(b.Sequence, Is.EqualTo(a.Sequence + 1));
            Assert.That(a.Tick, Is.EqualTo(10u));
            Assert.That(b.Epoch, Is.EqualTo(3u));
        }

        [Test]
        public void ClicksAreNeitherLostNorDuplicatedAt30And60And144Fps()
        {
            foreach (int fps in new[] { 30, 60, 144 })
            {
                (int Pressed, int Released) result = SimulateClicks(fps);

                Assert.That(result.Pressed, Is.EqualTo(ClickCount), "pressed at " + fps + " fps");
                Assert.That(result.Released, Is.EqualTo(ClickCount), "released at " + fps + " fps");
            }
        }

        // Events reach the buffer at frame boundaries; ticks run at a fixed 60 Hz, independent of frames.
        private static (int Pressed, int Released) SimulateClicks(int fps)
        {
            InputBuffer buffer = new InputBuffer();
            long[] pressAt = new long[ClickCount];
            int pressed = 0;
            int released = 0;
            int delivered = 0;
            uint tick = 0;
            long nextTick = TickMicroseconds;

            for (int i = 0; i < ClickCount; i++)
                pressAt[i] = FirstPressMicroseconds + PressSpacingMicroseconds * i;

            for (long now = 0; now <= SimulationEndMicroseconds; now += SimulationStepMicroseconds)
            {
                for (int i = 0; i < ClickCount; i++)
                    delivered = DeliverClick(buffer, pressAt[i], i, delivered, fps, now);

                if (now < nextTick)
                    continue;

                PlayerInputFrame frame = buffer.Consume(++tick, 1);

                if (frame.WasPressed(InputButtons.Jump))
                    pressed++;

                if (frame.WasReleased(InputButtons.Jump))
                    released++;

                nextTick += TickMicroseconds;
            }

            return (pressed, released);
        }

        // Delivers the press and release events of one click once their frame boundary has passed.
        private static int DeliverClick(InputBuffer buffer, long pressAt, int index, int delivered, int fps, long now)
        {
            if (delivered > 2 * index && Deliver(pressAt + ReleaseDelayMicroseconds, fps) > now)
                return delivered;

            if (delivered <= 2 * index && Deliver(pressAt, fps) <= now)
            {
                buffer.Press(InputButtons.Jump);
                delivered = 2 * index + 1;
            }

            if (delivered == 2 * index + 1 && Deliver(pressAt + ReleaseDelayMicroseconds, fps) <= now)
            {
                buffer.Release(InputButtons.Jump);
                delivered = 2 * index + 2;
            }

            return delivered;
        }

        // Rounds the event time up to the next frame boundary of the given frame rate.
        private static long Deliver(long eventUs, int fps) =>
            ((eventUs * fps + MicrosecondsPerSecond - 1) / MicrosecondsPerSecond) * MicrosecondsPerSecond / fps;
    }
}
