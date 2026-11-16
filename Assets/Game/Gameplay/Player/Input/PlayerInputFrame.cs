namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>One simulation command. Pressed/Released are edges: each reaches exactly one frame.</summary>
    public readonly struct PlayerInputFrame
    {
        public readonly uint Tick;
        public readonly uint Epoch;
        public readonly uint Sequence;
        public readonly float MoveX;
        public readonly float MoveY;
        public readonly float LookDeltaX;
        public readonly float LookDeltaY;
        public readonly InputButtons Held;
        public readonly InputButtons Pressed;
        public readonly InputButtons Released;

        public PlayerInputFrame(
            uint tick,
            uint epoch,
            uint sequence,
            float moveX,
            float moveY,
            float lookDeltaX,
            float lookDeltaY,
            InputButtons held,
            InputButtons pressed,
            InputButtons released)
        {
            Tick = tick;
            Epoch = epoch;
            Sequence = sequence;
            MoveX = moveX;
            MoveY = moveY;
            LookDeltaX = lookDeltaX;
            LookDeltaY = lookDeltaY;
            Held = held;
            Pressed = pressed;
            Released = released;
        }

        public bool WasPressed(InputButtons button) => (Pressed & button) != 0;

        public bool WasReleased(InputButtons button) => (Released & button) != 0;

        public bool IsHeld(InputButtons button) => (Held & button) != 0;
    }
}
