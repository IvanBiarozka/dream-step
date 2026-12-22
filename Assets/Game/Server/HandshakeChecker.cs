namespace DreamDuelArena.Server
{
    /// <summary>Decides whether a client may join; the order tells the client the most basic reason first.</summary>
    public static class HandshakeChecker
    {
        public static HandshakeResult Check(in HandshakeInfo server, in HandshakeInfo client, bool acceptsPlayers)
        {
            if (server.ProtocolVersion != client.ProtocolVersion)
                return HandshakeResult.ProtocolMismatch;

            if (server.ContentHash != client.ContentHash)
                return HandshakeResult.ContentMismatch;

            if (server.ConfigHash != client.ConfigHash)
                return HandshakeResult.ConfigMismatch;

            if (!acceptsPlayers)
                return HandshakeResult.ServerFull;

            return HandshakeResult.Accepted;
        }
    }
}
