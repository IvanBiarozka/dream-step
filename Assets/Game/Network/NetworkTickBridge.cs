using System;
using DreamDuelArena.Gameplay.Player;
using FishNet.Managing.Timing;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// The only place that turns Fish-Net TimeManager ticks into a TickContext for the simulation. Draft for T07a: it
    /// raises one event per network tick (never from frame callbacks); T07 connects it to MatchTickPipeline.Step.
    /// </summary>
    public sealed class NetworkTickBridge : IDisposable
    {
        private readonly TimeManager time;
        private readonly uint epoch;

        public event Action<TickContext> Ticked;

        public NetworkTickBridge(TimeManager time, uint epoch)
        {
            this.time = time ?? throw new ArgumentNullException(nameof(time));
            this.epoch = epoch;
            time.OnTick += HandleTick;
        }

        private void HandleTick() { Ticked?.Invoke(new TickContext(time.LocalTick, epoch, (float)time.TickDelta)); }

        public void Dispose() { time.OnTick -= HandleTick; }
    }
}
