using System;

namespace DreamDuelArena.Gameplay.Player
{
    [Flags]
    public enum InputButtons : byte
    {
        None = 0,
        Jump = 1 << 0,
        Slide = 1 << 1,
        Dash = 1 << 2,
        Attack = 1 << 3,
        Throw = 1 << 4,
        Block = 1 << 5,
    }

    public static class InputButtonsInfo
    {
        public const int Count = 6;
        public static InputButtons FromIndex(int index) => (InputButtons)(1 << index);
    }
}
