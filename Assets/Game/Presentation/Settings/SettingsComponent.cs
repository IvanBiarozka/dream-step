using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using DreamDuelArena.Application;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// The settings screen of the menu and of the pause: mouse sensitivity, field of view and the keys. It edits
    /// a private copy of the controls for rebinding and writes every change into ClientSettings at once.
    /// </summary>
    public sealed class SettingsComponent : MonoBehaviour
    {
        private const string CancelRebindingKey = "<Keyboard>/escape";
        private const string MousePosition = "<Mouse>/position";
        private const string MouseDelta = "<Mouse>/delta";

        [SerializeField] private GameObject panel;
        [SerializeField] private InputActionAsset controls;
        [SerializeField] private Slider sensitivity;
        [SerializeField] private Text sensitivityValue;
        [SerializeField] private Slider fieldOfView;
        [SerializeField] private Text fieldOfViewValue;
        [SerializeField] private KeyBindingRowComponent[] rows;
        [SerializeField] private Button resetKeys;
        [SerializeField] private Button done;

        private ClientSettings settings;
        private InputActionAsset editable;
        private InputActionRebindingExtensions.RebindingOperation rebinding;

        public event Action Closed;

        public bool IsShown => panel.activeSelf;
        public bool IsRebinding => rebinding != null;
        public ClientSettings Settings => settings;

        private void Awake()
        {
            sensitivity.onValueChanged.AddListener(OnSensitivityChanged);
            fieldOfView.onValueChanged.AddListener(OnFieldOfViewChanged);
            resetKeys.onClick.AddListener(OnResetKeys);
            done.onClick.AddListener(Close);

            foreach (KeyBindingRowComponent row in rows)
                row.Clicked += OnRowClicked;
        }

        private void OnDestroy()
        {
            sensitivity.onValueChanged.RemoveListener(OnSensitivityChanged);
            fieldOfView.onValueChanged.RemoveListener(OnFieldOfViewChanged);
            resetKeys.onClick.RemoveListener(OnResetKeys);
            done.onClick.RemoveListener(Close);

            foreach (KeyBindingRowComponent row in rows)
                row.Clicked -= OnRowClicked;

            StopRebinding();

            if (editable != null)
                Destroy(editable);
        }

        public void Bind(ClientSettings value)
        {
            settings = value;

            if (editable == null)
                editable = Instantiate(controls);

            editable.RemoveAllBindingOverrides();

            if (settings.BindingOverrides.Length > 0)
                editable.LoadBindingOverridesFromJson(settings.BindingOverrides);

            Refresh();
        }

        public void Open()
        {
            // A scene started without the client flow (a scripted spike run) still gets a working screen.
            if (settings == null)
                Bind(new ClientSettings());

            panel.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            StopRebinding();
            panel.SetActive(false);

            if (settings != null)
                settings.Commit();

            Closed?.Invoke();
        }

        public string DisplayedKey(int row) => rows[row].DisplayedKey;

        private void Refresh()
        {
            sensitivity.SetValueWithoutNotify(settings.Sensitivity);
            sensitivityValue.text = SettingsSystem.SensitivityText(settings.Sensitivity);
            fieldOfView.SetValueWithoutNotify(settings.FieldOfView);
            fieldOfViewValue.text = SettingsSystem.FieldOfViewText(settings.FieldOfView);

            foreach (KeyBindingRowComponent row in rows)
                row.ShowKey(SettingsSystem.KeyText(editable, SettingsSystem.Rows[row.Row]));
        }

        private void OnSensitivityChanged(float value)
        {
            settings.SetSensitivity(value);
            sensitivityValue.text = SettingsSystem.SensitivityText(settings.Sensitivity);
        }

        private void OnFieldOfViewChanged(float value)
        {
            settings.SetFieldOfView(value);
            fieldOfViewValue.text = SettingsSystem.FieldOfViewText(settings.FieldOfView);
        }

        private void OnRowClicked(int row)
        {
            if (rebinding != null)
                return;

            int index = SettingsSystem.BindingIndex(editable, SettingsSystem.Rows[row], out InputAction action);

            if (index == SettingsSystem.NoBinding)
                return;

            rows[row].ShowKey(SettingsSystem.WaitingForKey);
            rebinding = action.PerformInteractiveRebinding(index)
                .WithCancelingThrough(CancelRebindingKey)
                .WithControlsExcluding(MousePosition)
                .WithControlsExcluding(MouseDelta)
                .OnComplete(OnRebindFinished)
                .OnCancel(OnRebindFinished)
                .Start();
        }

        private void OnRebindFinished(InputActionRebindingExtensions.RebindingOperation operation)
        {
            StopRebinding();
            settings.SetBindingOverrides(editable.SaveBindingOverridesAsJson());
            Refresh();
        }

        private void OnResetKeys()
        {
            StopRebinding();
            editable.RemoveAllBindingOverrides();
            settings.SetBindingOverrides(string.Empty);
            Refresh();
        }

        private void StopRebinding()
        {
            if (rebinding == null)
                return;

            InputActionRebindingExtensions.RebindingOperation finished = rebinding;
            rebinding = null;
            finished.Dispose();
        }
    }
}
