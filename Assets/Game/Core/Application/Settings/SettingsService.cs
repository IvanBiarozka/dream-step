using System;

namespace DreamDuelArena.Application
{
    /// <summary>
    /// The player's settings for the whole run: loaded once at start, applied to ClientSettings, and written back
    /// when the settings screen is closed or a remembered choice (address, map) changes; whatever is still
    /// unwritten goes out on dispose. Never written per tick.
    /// </summary>
    public sealed class SettingsService : IDisposable
    {
        private readonly ISettingsStore store;
        private bool isDirty;
        private bool isDisposed;

        public ClientSettings Settings { get; } = new ClientSettings();
        public string LastAddress { get; private set; } = ServerAddress.LocalHost;
        public string LastMapId { get; private set; } = string.Empty;
        public SettingsSource LoadedFrom { get; private set; }
        public int Writes { get; private set; }

        public SettingsService(ISettingsStore store)
        {
            this.store = store;
            Settings.Changed += OnChanged;
            Settings.Committed += OnCommitted;
        }

        public void Load()
        {
            SettingsLoad loaded = store.Load();
            SettingsData data = SettingsMigration.Upgrade(loaded.Data);
            Settings.SetSensitivity(data.Sensitivity);
            Settings.SetFieldOfView(data.FieldOfView);
            Settings.SetBindingOverrides(data.BindingOverrides);
            LastAddress = data.LastAddress;
            LastMapId = data.LastMapId;
            LoadedFrom = loaded.Source;
            isDirty = false;
        }

        public void RememberAddress(string address)
        {
            if (address == LastAddress)
                return;

            LastAddress = address;
            Save();
        }

        public void RememberMap(string mapId)
        {
            if (string.IsNullOrEmpty(mapId) || mapId == LastMapId)
                return;

            LastMapId = mapId;
            Save();
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            if (isDirty)
                Save();

            isDisposed = true;
            Settings.Changed -= OnChanged;
            Settings.Committed -= OnCommitted;
        }

        private void OnChanged() => isDirty = true;

        private void OnCommitted()
        {
            if (isDirty)
                Save();
        }

        private void Save()
        {
            if (isDisposed)
                return;

            store.Save(Capture());
            isDirty = false;
            Writes++;
        }

        private SettingsData Capture() => new SettingsData
        {
            Sensitivity = Settings.Sensitivity,
            FieldOfView = Settings.FieldOfView,
            BindingOverrides = Settings.BindingOverrides,
            LastAddress = LastAddress,
            LastMapId = LastMapId,
        };
    }
}
