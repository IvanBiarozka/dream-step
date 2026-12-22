namespace DreamDuelArena.Gameplay.Match
{
    /// <summary>What the match rules need to know about one player at the end of a server tick.</summary>
    public readonly struct MatchContestant
    {
        public readonly bool IsAlive;
        public readonly bool IsOutOfBounds;
        public readonly bool IsInZone;

        public MatchContestant(bool isAlive, bool isOutOfBounds, bool isInZone)
        {
            IsAlive = isAlive;
            IsOutOfBounds = isOutOfBounds;
            IsInZone = isInZone;
        }

        /// <summary>A player out of the round: dead or past the technical boundary of the map.</summary>
        public bool HasLost => !IsAlive || IsOutOfBounds;
    }
}
