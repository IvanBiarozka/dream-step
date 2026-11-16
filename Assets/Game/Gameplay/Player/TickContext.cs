namespace DreamDuelArena.Gameplay.Player
{
    public readonly struct TickContext
    {
        public readonly uint Tick;
        public readonly uint Epoch;
        public readonly float DeltaTime;
        public readonly bool IsReplay;

        public TickContext(uint tick, uint epoch, float deltaTime, bool isReplay = false)
        {
            Tick = tick;
            Epoch = epoch;
            DeltaTime = deltaTime;
            IsReplay = isReplay;
        }
    }
}
