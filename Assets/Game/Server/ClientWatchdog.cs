namespace DreamDuelArena.Server
{
    public enum WatchdogState : byte
    {
        Active = 0,
        HeldReleased = 1,
        TimedOut = 2,
    }

    /// <summary>
    /// Counts the server ticks a client gave no sign of life (input or heartbeat): first its held buttons are
    /// released, then it times out and the match treats it as a technical loss. A timeout is final until Reset.
    /// </summary>
    public sealed class ClientWatchdog
    {
        public const int DefaultReleaseAfterTicks = 30;
        public const int DefaultTimeoutAfterTicks = 300;
        public const int HeartbeatIntervalTicks = 10;
        public const int HeartbeatGraceTicks = 25;

        private readonly int releaseAfterTicks;
        private readonly int timeoutAfterTicks;

        public ClientWatchdog(
            int releaseAfterTicks = DefaultReleaseAfterTicks,
            int timeoutAfterTicks = DefaultTimeoutAfterTicks)
        {
            this.releaseAfterTicks = releaseAfterTicks;
            this.timeoutAfterTicks = timeoutAfterTicks;
        }

        public WatchdogState State { get; private set; }
        public int SilentTicks { get; private set; }

        public WatchdogState Observe(bool isAlive)
        {
            if (State == WatchdogState.TimedOut)
                return State;

            if (isAlive)
            {
                SilentTicks = 0;
                State = WatchdogState.Active;
                return State;
            }

            SilentTicks++;

            if (SilentTicks >= timeoutAfterTicks)
                State = WatchdogState.TimedOut;
            else if (SilentTicks >= releaseAfterTicks)
                State = WatchdogState.HeldReleased;

            return State;
        }

        public void Reset()
        {
            SilentTicks = 0;
            State = WatchdogState.Active;
        }
    }
}
