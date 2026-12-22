namespace DreamDuelArena.Server
{
    public enum HandshakeResult : byte
    {
        Accepted = 0,
        ProtocolMismatch = 1,
        ContentMismatch = 2,
        ConfigMismatch = 3,
        ServerFull = 4,
    }
}
