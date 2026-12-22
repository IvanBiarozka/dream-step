using System;
using UnityEngine;
using UnityEngine.UI;
using DreamDuelArena.Application;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// The main menu: server address, Play, Host, Settings and Quit, and the reason the player came back. It
    /// reports the clicks; the client flow decides what happens. The settings screen is its own component.
    /// </summary>
    public sealed class MenuComponent : MonoBehaviour, IMenuView
    {
        private static readonly Color ErrorColor = new Color(1f, 0.45f, 0.4f);
        private static readonly Color InfoColor = new Color(0.85f, 0.85f, 0.85f);

        [SerializeField] private InputField address;
        [SerializeField] private Button play;
        [SerializeField] private Button host;
        [SerializeField] private Button settings;
        [SerializeField] private Button quit;
        [SerializeField] private Text notice;
        [SerializeField] private SettingsComponent settingsScreen;

        public event Action<string> PlayRequested;
        public event Action HostRequested;
        public event Action QuitRequested;

        public string DisplayedAddress => address.text;
        public string DisplayedNotice => notice.text;

        private void Awake()
        {
            play.onClick.AddListener(OnPlayClicked);
            host.onClick.AddListener(OnHostClicked);
            settings.onClick.AddListener(settingsScreen.Open);
            quit.onClick.AddListener(OnQuitClicked);
        }

        private void OnDestroy()
        {
            play.onClick.RemoveListener(OnPlayClicked);
            host.onClick.RemoveListener(OnHostClicked);
            settings.onClick.RemoveListener(settingsScreen.Open);
            quit.onClick.RemoveListener(OnQuitClicked);
        }

        public void UseSettings(ClientSettings value) => settingsScreen.Bind(value);

        public void Show(string lastAddress, ClientNotice reason)
        {
            address.text = lastAddress;
            notice.text = MenuSystem.NoticeText(reason);
            notice.color = MenuSystem.IsError(reason) ? ErrorColor : InfoColor;
            Debug.Log($"[Menu] shown address={lastAddress} notice={reason}");
        }

        private void OnPlayClicked() => PlayRequested?.Invoke(address.text);

        private void OnHostClicked() => HostRequested?.Invoke();

        private void OnQuitClicked() => QuitRequested?.Invoke();
    }
}
