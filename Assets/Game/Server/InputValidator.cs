using DreamDuelArena.Gameplay.Player;

namespace DreamDuelArena.Server
{
    /// <summary>
    /// Server-side gate for one client's input stream. A frame that no honest client could send is rejected
    /// (the caller plays neutral input instead) and a client that keeps sending such frames is disconnected.
    /// </summary>
    public static class InputValidator
    {
        // How far the client tick may drift from the lead it had at its first frame, in each direction.
        public const int MaxTicksAhead = 120;
        public const int MaxTicksBehind = 120;
        public const int EdgeWindowTicks = 60;
        public const int MaxEdgesPerWindow = 40;
        public const int DisconnectAfterRejects = 120;

        private const float AxisTolerance = 1.001f;

        public static bool TryAccept(
            in PlayerInputFrame frame,
            uint serverTick,
            uint expectedEpoch,
            ref ConnectionState state)
        {
            InputRejection rejection = Validate(frame, serverTick, expectedEpoch, ref state);

            if (rejection == InputRejection.None)
            {
                state.ConsecutiveRejects = 0;
                return true;
            }

            state.ConsecutiveRejects++;
            state.RejectedTotal++;
            state.LastRejection = rejection;
            return false;
        }

        private static InputRejection Validate(
            in PlayerInputFrame frame,
            uint serverTick,
            uint expectedEpoch,
            ref ConnectionState state)
        {
            if (frame.Epoch != expectedEpoch)
                return InputRejection.BadEpoch;

            if (!IsInRange(frame))
                return InputRejection.OutOfRange;

            if (((frame.Held | frame.Pressed | frame.Released) & ~InputSanitizer.AllButtons) != 0)
                return InputRejection.UnknownButtons;

            long lead = (long)frame.Tick - serverTick;

            if (state.HasBaseline && lead - state.BaselineLead > MaxTicksAhead)
                return InputRejection.TickTooFarAhead;

            if (state.HasBaseline && state.BaselineLead - lead > MaxTicksBehind)
                return InputRejection.TickTooOld;

            if (state.HasSequence && frame.Sequence <= state.LastSequence)
                return InputRejection.SequenceNotIncreasing;

            if (!TryCountEdges(frame, ref state))
                return InputRejection.EdgeRateExceeded;

            if (!state.HasBaseline)
            {
                state.HasBaseline = true;
                state.BaselineLead = lead;
            }

            state.HasSequence = true;
            state.LastSequence = frame.Sequence;
            return InputRejection.None;
        }

        private static bool IsInRange(in PlayerInputFrame frame)
        {
            return IsAxis(frame.MoveX)
                && IsAxis(frame.MoveY)
                && IsLook(frame.LookDeltaX)
                && IsLook(frame.LookDeltaY);
        }

        private static bool IsAxis(float value) =>
            float.IsFinite(value) && value >= -AxisTolerance && value <= AxisTolerance;

        private static bool IsLook(float value) =>
            float.IsFinite(value)
            && value >= -InputSanitizer.MaxLookCountsPerTick
            && value <= InputSanitizer.MaxLookCountsPerTick;

        private static bool TryCountEdges(in PlayerInputFrame frame, ref ConnectionState state)
        {
            if (frame.Tick - state.EdgeWindowStartTick >= EdgeWindowTicks || frame.Tick < state.EdgeWindowStartTick)
            {
                state.EdgeWindowStartTick = frame.Tick;
                state.EdgeCount = 0;
            }

            int edges = CountBits((byte)(frame.Pressed | frame.Released));

            if (state.EdgeCount + edges > MaxEdgesPerWindow)
                return false;

            state.EdgeCount += edges;
            return true;
        }

        private static int CountBits(byte value)
        {
            int count = 0;

            while (value != 0)
            {
                count += value & 1;
                value >>= 1;
            }

            return count;
        }
    }
}
