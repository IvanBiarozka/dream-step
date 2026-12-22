namespace DreamDuelArena.Application
{
    /// <summary>Why the client is back in the menu; None when the player simply left.</summary>
    public enum ClientNotice : byte
    {
        None,
        InvalidAddress,
        ConnectFailed,
        ServerFull,
        VersionMismatch,
        ConnectionLost,
        MatchOver,
    }
}
