namespace DreamDuelArena.Gameplay.Match
{
    /// <summary>
    /// Server-only state of one match between the players in slot 0 and slot 1. It is never replayed: the match
    /// advances once per server tick after the combat. Epoch grows with every round, so anything left from an
    /// earlier round can be told apart and dropped.
    /// </summary>
    public sealed class MatchState
    {
        public const int Slots = 2;

        public readonly int[] Wins = new int[Slots];

        // Capture progress in half ticks: a tick alone on the point adds two, a tick away removes one.
        public readonly int[] CaptureProgress = new int[Slots];

        public MatchPhase Phase;
        public int Round;
        public uint Epoch;
        public int TicksLeft;
        public int ConsecutiveDraws;
        public RoundResult LastResult;
        public int MatchWinnerSlot = RoundResult.NoWinner;

        /// <summary>Spawn point index for a slot: the sides swap every round.</summary>
        public int SpawnIndex(int slot) => (slot + Round + 1) % Slots;
    }
}
