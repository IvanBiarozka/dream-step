namespace DreamDuelArena.Gameplay.Match
{
    public enum RoundEndReason : byte
    {
        None,
        Elimination,
        BothEliminated,
        OutOfBounds,
        Capture,
        OvertimeExpired,
        Forfeit,
    }
}
