using DreamDuelArena.Gameplay.Player;
using FishNet.Object.Prediction;

namespace DreamDuelArena.Network
{
    /// <summary>The authoritative state of one player at a tick: everything a replay needs.</summary>
    public struct PlayerReconcileData : IReconcileData
    {
        public PlayerMoveState Move;
        public PlayerActionState Actions;
        private uint tick;

        public PlayerReconcileData(in PlayerMoveState move, in PlayerActionState actions)
        {
            Move = move;
            Actions = actions;
            tick = 0;
        }

        public PlayerSnapshot ToSnapshot() => new PlayerSnapshot(Move, Actions);

        public void Dispose()
        {
        }

        public uint GetTick() => tick;

        public void SetTick(uint value) => tick = value;
    }
}
