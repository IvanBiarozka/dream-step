using System;

namespace DreamDuelArena.Application
{
    /// <summary>
    /// What settings.json holds (docs/persistence.md). Public fields for the JSON serializer; a field missing in
    /// an older file keeps the default below. Values are not trusted: SettingsMigration clamps them on load.
    /// </summary>
    [Serializable]
    public sealed class SettingsData
    {
        public int SchemaVersion = SettingsMigration.CurrentVersion;
        public float Sensitivity = ClientSettings.DefaultSensitivity;
        public float FieldOfView = ClientSettings.DefaultFieldOfView;
        public string BindingOverrides = string.Empty;
        public string LastAddress = ServerAddress.LocalHost;
        public string LastMapId = string.Empty;
    }
}
