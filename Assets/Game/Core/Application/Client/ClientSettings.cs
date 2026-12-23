using System;

namespace DreamDuelArena.Application
{
    /// <summary>
    /// What the player set for this machine: mouse sensitivity, field of view and key bindings (Input System
    /// override JSON). Values are clamped on the way in; SettingsService saves them (settings.json).
    /// </summary>
    public sealed class ClientSettings
    {
        public const float MinSensitivity = 0.1f;
        public const float MaxSensitivity = 5f;
        public const float DefaultSensitivity = 1f;
        public const float MinFieldOfView = 60f;
        public const float MaxFieldOfView = 110f;
        public const float DefaultFieldOfView = 90f;

        public event Action Changed;

        /// <summary>The player is done editing (the settings screen closed): a good moment to save.</summary>
        public event Action Committed;

        /// <summary>Multiplies mouse counts before they are sent; the server keeps its own scale.</summary>
        public float Sensitivity { get; private set; } = DefaultSensitivity;

        public float FieldOfView { get; private set; } = DefaultFieldOfView;

        /// <summary>Input System binding overrides; empty means the default keys.</summary>
        public string BindingOverrides { get; private set; } = string.Empty;

        public void SetSensitivity(float value) => Change(Clamp(value, MinSensitivity, MaxSensitivity), FieldOfView);

        public void SetFieldOfView(float value) => Change(Sensitivity, Clamp(value, MinFieldOfView, MaxFieldOfView));

        public void Commit() => Committed?.Invoke();

        public void SetBindingOverrides(string json)
        {
            string value = json ?? string.Empty;

            if (value == BindingOverrides)
                return;

            BindingOverrides = value;
            Changed?.Invoke();
        }

        private void Change(float sensitivity, float fieldOfView)
        {
            if (sensitivity == Sensitivity && fieldOfView == FieldOfView)
                return;

            Sensitivity = sensitivity;
            FieldOfView = fieldOfView;
            Changed?.Invoke();
        }

        // NaN falls to the minimum, so a broken value can never reach the input or the camera.
        private static float Clamp(float value, float min, float max)
        {
            if (!(value >= min))
                return min;

            return value > max ? max : value;
        }
    }
}
