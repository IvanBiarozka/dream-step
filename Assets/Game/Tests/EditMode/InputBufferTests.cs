using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;

namespace DreamDuelArena.Tests
{
    public sealed class InputBufferTests
    {
        [Test]
        public void ShortJumpBetweenTicksReachesExactlyOneCommand()
        {
            var buffer = new InputBuffer();
            buffer.Press(InputButtons.Jump);
            buffer.Release(InputButtons.Jump);
            var first = buffer.Consume(1, 1);
            var second = buffer.Consume(2, 1);
            Assert.That(first.WasPressed(InputButtons.Jump), Is.True);
            Assert.That(first.WasReleased(InputButtons.Jump), Is.True);
            Assert.That(first.IsHeld(InputButtons.Jump), Is.False);
            Assert.That(second.Pressed, Is.EqualTo(InputButtons.None));
            Assert.That(second.Released, Is.EqualTo(InputButtons.None));
        }

        [Test]
        public void HeldBlockStaysHeldAndItsReleaseEdgeIsDeliveredOnce()
        {
            var buffer = new InputBuffer();
            buffer.Press(InputButtons.Block);
            Assert.That(buffer.Consume(1, 1).IsHeld(InputButtons.Block), Is.True);
            Assert.That(buffer.Consume(2, 1).IsHeld(InputButtons.Block), Is.True);
            buffer.Release(InputButtons.Block);
            var released = buffer.Consume(3, 1);
            Assert.That(released.WasReleased(InputButtons.Block), Is.True);
            Assert.That(released.IsHeld(InputButtons.Block), Is.False);
            Assert.That(buffer.Consume(4, 1).Released, Is.EqualTo(InputButtons.None));
        }

        [Test]
        public void RepeatedPressWhileHeldDoesNotCreateAnotherEdge()
        {
            var buffer = new InputBuffer();
            buffer.Press(InputButtons.Attack);
            buffer.Press(InputButtons.Attack);
            Assert.That(buffer.Consume(1, 1).WasPressed(InputButtons.Attack), Is.True);
            Assert.That(buffer.Consume(2, 1).WasPressed(InputButtons.Attack), Is.False);
        }

        [Test]
        public void MouseDeltaIsConsumedOnce()
        {
            var buffer = new InputBuffer();
            buffer.AddLook(3f, -2f);
            buffer.AddLook(1f, 1f);
            var first = buffer.Consume(1, 1);
            var second = buffer.Consume(2, 1);
            Assert.That(first.LookDeltaX, Is.EqualTo(4f));
            Assert.That(first.LookDeltaY, Is.EqualTo(-1f));
            Assert.That(second.LookDeltaX, Is.Zero);
            Assert.That(second.LookDeltaY, Is.Zero);
        }

        [Test]
        public void ClickQueueIsBoundedAndDrainsOnePressPerTick()
        {
            var buffer = new InputBuffer();
            for (int i = 0; i < 10; i++)
            {
                buffer.Press(InputButtons.Attack);
                buffer.Release(InputButtons.Attack);
            }
            int pressedTicks = 0;
            for (uint tick = 1; tick <= 10; tick++)
                if (buffer.Consume(tick, 1).WasPressed(InputButtons.Attack)) pressedTicks++;
            Assert.That(pressedTicks, Is.EqualTo(InputBuffer.MaxQueuedPresses));
        }

        [Test]
        public void DisabledContextDropsEdgesAndReportsNeutralCommands()
        {
            var buffer = new InputBuffer();
            buffer.Press(InputButtons.Jump);
            buffer.AddLook(5f, 5f);
            buffer.SetMove(1f, 0f);
            buffer.RequestContext(InputContext.Disabled);
            var disabled = buffer.Consume(1, 1);
            Assert.That(disabled.Held | disabled.Pressed | disabled.Released, Is.EqualTo(InputButtons.None));
            Assert.That(disabled.MoveX, Is.Zero);
            Assert.That(disabled.LookDeltaX, Is.Zero);

            buffer.Press(InputButtons.Dash); // pressed while disabled: no edge
            buffer.RequestContext(InputContext.Gameplay);
            var enabled = buffer.Consume(2, 1);
            Assert.That(enabled.Pressed, Is.EqualTo(InputButtons.None));
            Assert.That(enabled.IsHeld(InputButtons.Dash), Is.True);
            Assert.That(enabled.MoveX, Is.EqualTo(1f));
        }

        [Test]
        public void ContextChangeWaitsForTheDefinedApplyPoint()
        {
            var buffer = new InputBuffer();
            buffer.RequestContext(InputContext.Disabled);
            Assert.That(buffer.IsEnabled, Is.True);
            Assert.That(buffer.ApplyContext(), Is.True);
            Assert.That(buffer.IsEnabled, Is.False);
            Assert.That(buffer.ApplyContext(), Is.False);
        }

        [Test]
        public void InvalidInputIsIgnoredAndMoveIsClampedToUnitLength()
        {
            var buffer = new InputBuffer();
            buffer.SetMove(float.NaN, 1f);
            buffer.AddLook(float.PositiveInfinity, 0f);
            var invalid = buffer.Consume(1, 1);
            Assert.That(invalid.MoveX, Is.Zero);
            Assert.That(invalid.MoveY, Is.Zero);
            Assert.That(invalid.LookDeltaX, Is.Zero);

            buffer.SetMove(3f, 4f);
            var frame = buffer.Consume(2, 1);
            Assert.That(frame.MoveX * frame.MoveX + frame.MoveY * frame.MoveY, Is.EqualTo(1f).Within(1e-5f));
        }

        [Test]
        public void SequenceIncreasesAndFramesCarryTickAndEpoch()
        {
            var buffer = new InputBuffer();
            var a = buffer.Consume(10, 3);
            var b = buffer.Consume(11, 3);
            Assert.That(b.Sequence, Is.EqualTo(a.Sequence + 1));
            Assert.That(a.Tick, Is.EqualTo(10u));
            Assert.That(b.Epoch, Is.EqualTo(3u));
        }

        [Test]
        public void ClicksAreNeitherLostNorDuplicatedAt30And60And144Fps()
        {
            foreach (int fps in new[] { 30, 60, 144 })
            {
                var result = SimulateClicks(fps);
                Assert.That(result.Pressed, Is.EqualTo(5), "pressed at " + fps + " fps");
                Assert.That(result.Released, Is.EqualTo(5), "released at " + fps + " fps");
            }
        }

        // Events reach the buffer at frame boundaries; ticks run at a fixed 60 Hz, independent of frames.
        private static (int Pressed, int Released) SimulateClicks(int fps)
        {
            const long tickUs = 16667;
            var buffer = new InputBuffer();
            long[] pressAt = new long[5];
            for (int i = 0; i < 5; i++) pressAt[i] = 100000 + 250000L * i;
            int pressed = 0, released = 0, delivered = 0;
            uint tick = 0;
            long nextTick = tickUs;
            for (long now = 0; now <= 1800000; now += 100)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (delivered > 2 * i && Deliver(pressAt[i] + 20000, fps) > now) continue;
                    if (delivered <= 2 * i && Deliver(pressAt[i], fps) <= now) { buffer.Press(InputButtons.Jump); delivered = 2 * i + 1; }
                    if (delivered == 2 * i + 1 && Deliver(pressAt[i] + 20000, fps) <= now) { buffer.Release(InputButtons.Jump); delivered = 2 * i + 2; }
                }
                if (now >= nextTick)
                {
                    var frame = buffer.Consume(++tick, 1);
                    if (frame.WasPressed(InputButtons.Jump)) pressed++;
                    if (frame.WasReleased(InputButtons.Jump)) released++;
                    nextTick += tickUs;
                }
            }
            return (pressed, released);
        }

        private static long Deliver(long eventUs, int fps) =>
            ((eventUs * fps + 999999) / 1000000) * 1000000 / fps;
    }
}
