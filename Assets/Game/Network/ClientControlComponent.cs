using UnityEngine;
using UnityEngine.InputSystem;
using DreamDuelArena.Application;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Presentation;
using FishNet;
using FishNet.Managing;

namespace DreamDuelArena.Network
{
    using Application = UnityEngine.Application;

    /// <summary>
    /// Decides whether the local player is in control: the window has focus and no pause, connecting or results
    /// screen covers the arena. Then the cursor is locked and input flows; otherwise the cursor is free and the
    /// player stands still. Losing focus also drops held keys, whose release the window may never see.
    /// </summary>
    public sealed class ClientControlComponent : MonoBehaviour
    {
        private const string PauseBinding = "<Keyboard>/escape";

        private NetworkManager manager;
        private PlayerInputComponent input;
        private PauseHudComponent pause;
        private ConnectionHudComponent connection;
        private ResultsHudComponent results;
        private SettingsComponent settingsScreen;
        private ClientSettings settings;
        private InputAction pauseKey;
        private bool isFocused = true;
        private bool isPlaying;
        private bool hasApplied;

        public bool IsPlaying => isPlaying;

        private void Start()
        {
            manager = InstanceFinder.NetworkManager;
            pause = FindAnyObjectByType<PauseHudComponent>(FindObjectsInactive.Include);
            connection = FindAnyObjectByType<ConnectionHudComponent>(FindObjectsInactive.Include);
            results = FindAnyObjectByType<ResultsHudComponent>(FindObjectsInactive.Include);
            settingsScreen = FindAnyObjectByType<SettingsComponent>(FindObjectsInactive.Include);

            if (pause != null && settingsScreen != null)
                pause.SettingsRequested += settingsScreen.Open;

            pauseKey = new InputAction("Pause", InputActionType.Button, PauseBinding);
            pauseKey.performed += OnPauseKey;
            pauseKey.Enable();
            Application.focusChanged += OnFocusChanged;

            if (manager != null)
                manager.TimeManager.OnUpdate += OnFrame;
        }

        private void OnDestroy()
        {
            Application.focusChanged -= OnFocusChanged;

            if (pause != null && settingsScreen != null)
                pause.SettingsRequested -= settingsScreen.Open;

            if (settings != null)
                settings.Changed -= ApplySettings;

            if (pauseKey != null)
            {
                pauseKey.performed -= OnPauseKey;
                pauseKey.Dispose();
            }

            if (manager != null)
                manager.TimeManager.OnUpdate -= OnFrame;

            // The menu needs the pointer back whatever happened here.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        /// <summary>The local human player whose input this component switches on and off.</summary>
        public void Control(PlayerInputComponent local)
        {
            input = local;
            hasApplied = false;
            ApplySettings();
        }

        /// <summary>The player's sensitivity and keys; they reach the input at once, even mid-match.</summary>
        public void UseSettings(ClientSettings value)
        {
            settings = value;
            settings.Changed += ApplySettings;
            ApplySettings();
        }

        private void ApplySettings()
        {
            if (input == null || settings == null)
                return;

            input.SetLookScale(settings.Sensitivity);
            input.SetBindingOverrides(settings.BindingOverrides);
        }

        private void OnPauseKey(InputAction.CallbackContext context)
        {
            // The settings screen closes with its own button: Escape there cancels a key being rebound.
            if (pause == null || (settingsScreen != null && settingsScreen.IsShown))
                return;

            if (pause.IsShown)
                pause.Hide();
            else if (input != null && !IsOutOfMatch())
                pause.Show();
        }

        private void OnFocusChanged(bool focused)
        {
            isFocused = focused;

            if (!focused && input != null)
                input.Buffer.Clear();
        }

        private void OnFrame()
        {
            // A dedicated server has no player, cursor or screens to look after.
            if (!manager.IsClientStarted && input == null)
                return;

            // A results or connecting screen replaces the pause screen.
            if (IsPaused() && IsOutOfMatch())
                pause.Hide();

            bool isSettingsOpen = settingsScreen != null && settingsScreen.IsShown;
            bool playing = input != null && isFocused && !IsPaused() && !IsOutOfMatch() && !isSettingsOpen;

            if (hasApplied && playing == isPlaying)
                return;

            hasApplied = true;
            isPlaying = playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;

            if (input != null)
                input.RequestContext(playing ? InputContext.Gameplay : InputContext.Disabled);

            Debug.Log($"[Control] playing={playing}");
        }

        private bool IsPaused() => pause != null && pause.IsShown;

        // Connecting or results: no match to play, and the screen needs the pointer for its buttons.
        private bool IsOutOfMatch() =>
            (connection != null && connection.IsShown) || (results != null && results.IsShown);
    }
}
