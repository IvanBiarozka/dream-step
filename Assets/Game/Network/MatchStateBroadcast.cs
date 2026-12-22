using FishNet.Broadcast;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// The match as the clients see it. Revision grows with every message, so a client drops a repeated or late
    /// one and a finished round cannot be applied twice. Owner ids are -1 where nobody is meant.
    /// </summary>
    public struct MatchStateBroadcast : IBroadcast
    {
        public uint Revision;
        public byte Phase;
        public ushort Round;
        public uint Epoch;
        public int FirstOwnerId;
        public int SecondOwnerId;
        public byte FirstWins;
        public byte SecondWins;
        public ushort SecondsLeft;
        public byte FirstCapturePercent;
        public byte SecondCapturePercent;
        public int LastWinnerOwnerId;
        public byte LastReason;
        public int MatchWinnerOwnerId;
        public ushort ConsecutiveDraws;

        // After the match: bit 0 and bit 1 are the rematch votes of slot 0 and slot 1.
        public byte RematchVotes;
        public byte PlayersPresent;
    }
}
