using System;

namespace DreamDuelArena.Application
{
    /// <summary>
    /// Brings settings from any version of the file to the current one and makes every value safe to use. There
    /// is one version so far; a new one adds a step here, so an old file never breaks the game.
    /// </summary>
    public static class SettingsMigration
    {
        public const int CurrentVersion = 1;

        // Long enough for any real binding override set; a bigger value is not ours to trust.
        private const int MaxBindingOverridesLength = 64 * 1024;
        private const int MaxTextLength = 256;

        public static SettingsData Upgrade(SettingsData loaded)
        {
            SettingsData data = loaded ?? new SettingsData();

            // Version 0 never shipped; a newer file than this game keeps the fields it knows.
            data.SchemaVersion = CurrentVersion;
            data.Sensitivity = Clamp(data.Sensitivity, ClientSettings.MinSensitivity, ClientSettings.MaxSensitivity);
            data.FieldOfView = Clamp(data.FieldOfView, ClientSettings.MinFieldOfView, ClientSettings.MaxFieldOfView);
            data.BindingOverrides = Limit(data.BindingOverrides, MaxBindingOverridesLength, string.Empty);
            data.LastAddress = Limit(data.LastAddress, MaxTextLength, ServerAddress.LocalHost);
            data.LastMapId = Limit(data.LastMapId, MaxTextLength, string.Empty);

            if (data.LastAddress.Length == 0)
                data.LastAddress = ServerAddress.LocalHost;

            return data;
        }

        private static float Clamp(float value, float min, float max)
        {
            if (float.IsNaN(value))
                return min;

            return Math.Min(Math.Max(value, min), max);
        }

        private static string Limit(string value, int maxLength, string fallback)
        {
            if (value == null || value.Length > maxLength)
                return fallback;

            return value.Trim();
        }
    }
}
