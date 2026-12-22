using FishNet.Broadcast;

namespace DreamDuelArena.Network
{
    /// <summary>Sent by a client right after it connects: what it was built with.</summary>
    public struct HandshakeBroadcast : IBroadcast
    {
        public int ProtocolVersion;
        public uint ContentHash;
        public uint ConfigHash;
    }

    /// <summary>The server's answer; the value is a DreamDuelArena.Server.HandshakeResult.</summary>
    public struct HandshakeResponseBroadcast : IBroadcast
    {
        public byte Result;
    }
}
