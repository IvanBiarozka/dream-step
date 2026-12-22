using DreamDuelArena.Gameplay.Match;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// The match seen from the local player: "local" and "enemy" instead of the server's slots. The network
    /// builds it from the last match message; the HUD only reads it.
    /// </summary>
    public readonly struct MatchHudSnapshot
    {
        public readonly MatchPhase Phase;
        public readonly int Round;
        public readonly int LocalWins;
        public readonly int EnemyWins;
        public readonly int SecondsLeft;
        public readonly int LocalCapturePercent;
        public readonly int EnemyCapturePercent;
        public readonly HudOutcome RoundOutcome;
        public readonly RoundEndReason Reason;
        public readonly HudOutcome MatchOutcome;

        // The results screen: who asked for a rematch, and whether the opponent is still there to answer.
        public readonly bool LocalWantsRematch;
        public readonly bool EnemyWantsRematch;
        public readonly bool IsEnemyPresent;

        public MatchHudSnapshot(
            MatchPhase phase,
            int round,
            int localWins,
            int enemyWins,
            int secondsLeft,
            int localCapturePercent,
            int enemyCapturePercent,
            HudOutcome roundOutcome,
            RoundEndReason reason,
            HudOutcome matchOutcome,
            bool localWantsRematch = false,
            bool enemyWantsRematch = false,
            bool isEnemyPresent = true)
        {
            Phase = phase;
            Round = round;
            LocalWins = localWins;
            EnemyWins = enemyWins;
            SecondsLeft = secondsLeft;
            LocalCapturePercent = localCapturePercent;
            EnemyCapturePercent = enemyCapturePercent;
            RoundOutcome = roundOutcome;
            Reason = reason;
            MatchOutcome = matchOutcome;
            LocalWantsRematch = localWantsRematch;
            EnemyWantsRematch = enemyWantsRematch;
            IsEnemyPresent = isEnemyPresent;
        }
    }
}
