namespace DreamDuelArena.Application
{
    /// <summary>The result of reading settings: the data (null when nothing usable was found) and its source.</summary>
    public readonly struct SettingsLoad
    {
        public readonly SettingsData Data;
        public readonly SettingsSource Source;

        public SettingsLoad(SettingsData data, SettingsSource source)
        {
            Data = data;
            Source = source;
        }
    }
}
