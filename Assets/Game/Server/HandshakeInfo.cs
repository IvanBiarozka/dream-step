namespace DreamDuelArena.Server
{
    /// <summary>What a client and a server must agree on before the client may join a match.</summary>
    public readonly struct HandshakeInfo
    {
        public readonly int ProtocolVersion;
        public readonly uint ContentHash;
        public readonly uint ConfigHash;

        public HandshakeInfo(int protocolVersion, uint contentHash, uint configHash)
        {
            ProtocolVersion = protocolVersion;
            ContentHash = contentHash;
            ConfigHash = configHash;
        }
    }
}
