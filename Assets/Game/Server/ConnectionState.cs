namespace DreamDuelArena.Server
{
    /// <summary>
    /// What the server remembers about one client's input stream. BaselineLead is how far the client's tick
    /// counter was ahead of the server's at the first accepted frame: the two counters start at different
    /// moments, so only a change of that lead says something about the client.
    /// </summary>
    public struct ConnectionState
    {
        public uint LastSequence;
        public bool HasSequence;
        public bool HasBaseline;
        public long BaselineLead;
        public uint EdgeWindowStartTick;
        public int EdgeCount;
        public int ConsecutiveRejects;
        public int RejectedTotal;
        public InputRejection LastRejection;

        public bool ShouldDisconnect => ConsecutiveRejects >= InputValidator.DisconnectAfterRejects;
    }
}
