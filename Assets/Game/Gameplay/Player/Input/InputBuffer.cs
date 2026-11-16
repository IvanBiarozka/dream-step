using System;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Latches input between simulation ticks. Callbacks write at any time; Consume reads once per tick.
    /// A press queued by a short click is not lost, never reported twice, and the queue is bounded.
    /// </summary>
    public sealed class InputBuffer
    {
        public const int MaxQueuedPresses = 2;
        public const float MaxLookAccumulation = 10000f;

        private const float MaxMoveLength = 1f;

        private readonly byte[] queuedPresses = new byte[InputButtonsInfo.Count];
        private InputButtons physicalHeld;
        private InputButtons releaseLatch;
        private float moveX;
        private float moveY;
        private float lookX;
        private float lookY;
        private uint sequence;
        private InputContext requested = InputContext.Gameplay;
        private InputContext applied = InputContext.Gameplay;

        public InputContext Context => applied;
        public InputContext RequestedContext => requested;
        public bool IsEnabled => applied == InputContext.Gameplay;

        /// <summary>
        /// Records the requested context; it takes effect at the next ApplyContext (frame pass or Consume).
        /// </summary>
        public void RequestContext(InputContext context) => requested = context;

        /// <summary>Applies a pending context change at a defined point. Returns true when it changed.</summary>
        public bool ApplyContext()
        {
            if (requested == applied)
                return false;

            applied = requested;

            if (applied != InputContext.Gameplay)
                DiscardPending();

            return true;
        }

        /// <summary>Stores the move axis; non-finite input zeroes it and length is clamped to one.</summary>
        public void SetMove(float x, float y)
        {
            if (!IsFinite(x) || !IsFinite(y))
            {
                moveX = 0f;
                moveY = 0f;
                return;
            }

            float sqr = x * x + y * y;

            if (sqr > MaxMoveLength)
            {
                float inv = 1f / (float)Math.Sqrt(sqr);
                x *= inv;
                y *= inv;
            }

            moveX = x;
            moveY = y;
        }

        public void AddLook(float dx, float dy)
        {
            if (!IsEnabled || !IsFinite(dx) || !IsFinite(dy))
                return;

            lookX = Clamp(lookX + dx);
            lookY = Clamp(lookY + dy);
        }

        public void Press(InputButtons button)
        {
            for (int i = 0; i < InputButtonsInfo.Count; i++)
            {
                InputButtons flag = InputButtonsInfo.FromIndex(i);

                if ((button & flag) == 0 || (physicalHeld & flag) != 0)
                    continue;

                physicalHeld |= flag;

                if (IsEnabled && queuedPresses[i] < MaxQueuedPresses)
                    queuedPresses[i]++;
            }
        }

        public void Release(InputButtons button)
        {
            InputButtons changed = button & physicalHeld;

            if (changed == InputButtons.None)
                return;

            physicalHeld &= ~changed;

            if (IsEnabled)
                releaseLatch |= changed;
        }

        /// <summary>Builds the command for one tick and consumes edges and look delta.</summary>
        public PlayerInputFrame Consume(uint tick, uint epoch)
        {
            ApplyContext();
            sequence++;

            if (!IsEnabled)
                return CreateNeutralFrame(tick, epoch);

            InputButtons pressed = InputButtons.None;

            for (int i = 0; i < InputButtonsInfo.Count; i++)
            {
                if (queuedPresses[i] == 0)
                    continue;

                queuedPresses[i]--;
                pressed |= InputButtonsInfo.FromIndex(i);
            }

            InputButtons released = releaseLatch;
            releaseLatch = InputButtons.None;

            PlayerInputFrame frame = new PlayerInputFrame(
                tick,
                epoch,
                sequence,
                moveX,
                moveY,
                lookX,
                lookY,
                physicalHeld,
                pressed,
                released);

            lookX = 0f;
            lookY = 0f;
            return frame;
        }

        /// <summary>Drops all state, e.g. when the owner is reset between rounds.</summary>
        public void Clear()
        {
            physicalHeld = InputButtons.None;
            moveX = 0f;
            moveY = 0f;
            DiscardPending();
        }

        private void DiscardPending()
        {
            Array.Clear(queuedPresses, 0, queuedPresses.Length);
            releaseLatch = InputButtons.None;
            lookX = 0f;
            lookY = 0f;
        }

        private PlayerInputFrame CreateNeutralFrame(uint tick, uint epoch) => new PlayerInputFrame(
            tick,
            epoch,
            sequence,
            0f,
            0f,
            0f,
            0f,
            InputButtons.None,
            InputButtons.None,
            InputButtons.None);

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static float Clamp(float value)
        {
            if (value > MaxLookAccumulation)
                return MaxLookAccumulation;

            if (value < -MaxLookAccumulation)
                return -MaxLookAccumulation;

            return value;
        }
    }
}
