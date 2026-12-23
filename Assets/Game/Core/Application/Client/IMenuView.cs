using System;

namespace DreamDuelArena.Application
{
    /// <summary>The main menu as the client flow sees it: what the player asked for, and what to show.</summary>
    public interface IMenuView
    {
        event Action<string> PlayRequested;
        /// <summary>The player hosts a game on the chosen map (an id of the map catalog).</summary>
        event Action<string> HostRequested;

        /// <summary>The player practises alone on the chosen map: no opponent, no match, nothing recorded.</summary>
        event Action<string> TrainingRequested;
        event Action QuitRequested;

        /// <summary>The settings the menu's settings screen edits; given once, right after loading.</summary>
        void UseSettings(ClientSettings settings);

        /// <summary>Shows the menu with the last address and why the player came back, if there is a reason.</summary>
        /// <param name="mapId">The map chosen last time; the menu offers it again.</param>
        void Show(string address, string mapId, ClientNotice notice);
    }
}
