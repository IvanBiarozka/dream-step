namespace DreamDuelArena.Gameplay.Match
{
    /// <summary>What one match tick changed; the server glue resets the map or publishes on these.</summary>
    public enum MatchEvent : byte
    {
        None,
        RoundStarted,
        RoundLive,
        OvertimeStarted,
        RoundEnded,
        MatchFinished,
        RematchVoted,
    }
}
