using System;
using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// The pause screen over a running match (the match itself goes on): continue, settings, leave to the menu.
    /// It only reports the clicks.
    /// </summary>
    public sealed class PauseHudComponent : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resume;
        [SerializeField] private Button settings;
        [SerializeField] private Button leave;

        public event Action SettingsRequested;
        public event Action LeaveRequested;

        public bool IsShown => panel.activeSelf;

        private void Awake()
        {
            resume.onClick.AddListener(Hide);
            settings.onClick.AddListener(OnSettingsClicked);
            leave.onClick.AddListener(OnLeaveClicked);
        }

        private void OnDestroy()
        {
            resume.onClick.RemoveListener(Hide);
            settings.onClick.RemoveListener(OnSettingsClicked);
            leave.onClick.RemoveListener(OnLeaveClicked);
        }

        public void Show() => panel.SetActive(true);

        public void Hide() => panel.SetActive(false);

        private void OnSettingsClicked() => SettingsRequested?.Invoke();

        private void OnLeaveClicked() => LeaveRequested?.Invoke();
    }
}
