namespace DreamDuelArena.Application
{
    /// <summary>How the client enters the arena: join a server, host a duel, or train alone.</summary>
    public enum ArenaMode : byte
    {
        Join,
        Host,
        Training,
    }
}
