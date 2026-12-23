namespace DreamDuelArena.Application
{
    /// <summary>
    /// Where settings live between runs. The file is tiny and written rarely (closing the settings screen, starting
    /// a game, quitting), so both calls are synchronous and therefore never overlap.
    /// </summary>
    public interface ISettingsStore
    {
        SettingsLoad Load();

        void Save(SettingsData data);
    }
}
