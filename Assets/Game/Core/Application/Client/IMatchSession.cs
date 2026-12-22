using System;

namespace DreamDuelArena.Application
{
    /// <summary>One connection to a game server inside the arena scene; it ends once, with a reason.</summary>
    public interface IMatchSession
    {
        /// <summary>None means the player left on purpose.</summary>
        event Action<ClientNotice> Ended;

        /// <summary>The settings the arena applies (camera, mouse, keys) and its pause screen edits.</summary>
        void UseSettings(ClientSettings settings);

        void Connect(ServerAddress address);

        /// <summary>Runs the server in this process and joins it; the opponent connects to this machine.</summary>
        void Host(ushort port, string mapId);

        /// <summary>Runs a closed local server without a match and joins it alone, for training.</summary>
        void Train(string mapId);
    }
}
