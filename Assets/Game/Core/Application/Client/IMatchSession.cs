using System;

namespace DreamDuelArena.Application
{
    /// <summary>One connection to a game server inside the arena scene; it ends once, with a reason.</summary>
    public interface IMatchSession
    {
        /// <summary>None means the player left on purpose.</summary>
        event Action<ClientNotice> Ended;

        void Connect(ServerAddress address);

        /// <summary>Runs the server in this process and joins it; the opponent connects to this machine.</summary>
        void Host(ushort port);
    }
}
