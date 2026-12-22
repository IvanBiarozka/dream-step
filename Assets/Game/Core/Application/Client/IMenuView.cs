using System;

namespace DreamDuelArena.Application
{
    /// <summary>The main menu as the client flow sees it: what the player asked for, and what to show.</summary>
    public interface IMenuView
    {
        event Action<string> PlayRequested;
        event Action HostRequested;
        event Action QuitRequested;

        /// <summary>Shows the menu with the last address and why the player came back, if there is a reason.</summary>
        void Show(string address, ClientNotice notice);
    }
}
