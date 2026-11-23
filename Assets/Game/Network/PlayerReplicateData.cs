using DreamDuelArena.Gameplay.Player;
using FishNet.Object.Prediction;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// One tick of a player's input as it travels to the server and back into replays. Look deltas are mouse
    /// counts; the simulation scales them, so client and server scale identically.
    /// </summary>
    public struct PlayerReplicateData : IReplicateData
    {
        public float MoveX;
        public float MoveY;
        public float LookX;
        public float LookY;
        public byte Held;
        public byte Pressed;
        private uint tick;

        public PlayerReplicateData(in PlayerInputFrame frame)
        {
            MoveX = frame.MoveX;
            MoveY = frame.MoveY;
            LookX = frame.LookDeltaX;
            LookY = frame.LookDeltaY;
            Held = (byte)frame.Held;
            Pressed = (byte)frame.Pressed;
            tick = 0;
        }

        /// <summary>The frame the simulation consumes; the network tick doubles as the sequence number.</summary>
        public PlayerInputFrame ToFrame(uint epoch) => new PlayerInputFrame(
            tick,
            epoch,
            tick,
            MoveX,
            MoveY,
            LookX,
            LookY,
            (InputButtons)Held,
            (InputButtons)Pressed,
            InputButtons.None);

        public void Dispose()
        {
        }

        public uint GetTick() => tick;

        public void SetTick(uint value) => tick = value;
    }
}
