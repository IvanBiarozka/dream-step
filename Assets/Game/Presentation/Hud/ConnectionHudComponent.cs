using System;
using UnityEngine;
using UnityEngine.UI;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// Covers the arena while the client connects and waits for the opponent, with a Cancel button. The network
    /// session tells it what to show and hears the cancel.
    /// </summary>
    public sealed class ConnectionHudComponent : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text status;
        [SerializeField] private Button cancel;

        public event Action CancelRequested;

        public bool IsShown => panel.activeSelf;
        public string DisplayedStatus => status.text;

        private void Awake() => cancel.onClick.AddListener(OnCancelClicked);

        private void OnDestroy() => cancel.onClick.RemoveListener(OnCancelClicked);

        public void ShowConnecting(string address) => Show(MenuSystem.ConnectingText(address));

        public void ShowWaiting() => Show(MenuSystem.WaitingText);

        public void Hide() => panel.SetActive(false);

        private void Show(string text)
        {
            status.text = text;
            panel.SetActive(true);
        }

        private void OnCancelClicked() => CancelRequested?.Invoke();
    }
}
