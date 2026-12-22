namespace DreamDuelArena.Gameplay.Match
{
    /// <summary>The immutable result of one round; WinnerSlot is NoWinner for a draw.</summary>
    public readonly struct RoundResult
    {
        public const int NoWinner = -1;

        public readonly int Round;
        public readonly int WinnerSlot;
        public readonly RoundEndReason Reason;

        public RoundResult(int round, int winnerSlot, RoundEndReason reason)
        {
            Round = round;
            WinnerSlot = winnerSlot;
            Reason = reason;
        }

        public bool IsDraw => WinnerSlot == NoWinner;
    }
}
