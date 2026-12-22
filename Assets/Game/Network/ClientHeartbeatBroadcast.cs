using FishNet.Broadcast;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Proof of life. Fish-Net stops sending default (idle) input, so silence in the input stream cannot
    /// tell a standing player from a lost one.
    /// </summary>
    public struct ClientHeartbeatBroadcast : IBroadcast
    {
        public uint Tick;
    }
}
