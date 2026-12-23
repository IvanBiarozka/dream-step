using System;
using UnityEngine;
using UnityEngine.UI;
using DreamDuelArena.Application;
using DreamDuelArena.Gameplay.Maps;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// The main menu: server address, Play, the map to host or train on, Host, Training, Settings and Quit, and the
    /// reason the player came back. It
    /// reports the clicks; the client flow decides what happens. The settings screen is its own component.
    /// </summary>
    public sealed class MenuComponent : MonoBehaviour, IMenuView
    {
        private static readonly Color ErrorColor = new Color(1f, 0.45f, 0.4f);
        private static readonly Color InfoColor = new Color(0.85f, 0.85f, 0.85f);

        [SerializeField] private InputField address;
        [SerializeField] private Button play;
        [SerializeField] private Button host;
        [SerializeField] private Button training;
        [SerializeField] private Button settings;
        [SerializeField] private Button quit;
        [SerializeField] private Text notice;
        [SerializeField] private SettingsComponent settingsScreen;
        [SerializeField] private MapCatalog maps;
        [SerializeField] private Button mapChoice;
        [SerializeField] private Text mapLabel;

        private MapDefinition chosenMap;

        public event Action<string> PlayRequested;
        public event Action<string> HostRequested;
        public event Action<string> TrainingRequested;
        public event Action QuitRequested;

        public string DisplayedAddress => address.text;
        public string DisplayedNotice => notice.text;
        public string ChosenMapId => chosenMap != null ? chosenMap.Id : string.Empty;

        private void Awake()
        {
            mapChoice.onClick.AddListener(NextMap);
            ShowMap(maps != null ? maps.Default : null);
            play.onClick.AddListener(OnPlayClicked);
            host.onClick.AddListener(OnHostClicked);
            training.onClick.AddListener(OnTrainingClicked);
            settings.onClick.AddListener(settingsScreen.Open);
            quit.onClick.AddListener(OnQuitClicked);
        }

        private void OnDestroy()
        {
            mapChoice.onClick.RemoveListener(NextMap);
            play.onClick.RemoveListener(OnPlayClicked);
            host.onClick.RemoveListener(OnHostClicked);
            training.onClick.RemoveListener(OnTrainingClicked);
            settings.onClick.RemoveListener(settingsScreen.Open);
            quit.onClick.RemoveListener(OnQuitClicked);
        }

        public void UseSettings(ClientSettings value) => settingsScreen.Bind(value);

        public void Show(string lastAddress, string lastMapId, ClientNotice reason)
        {
            address.text = lastAddress;

            if (maps != null && maps.TryFind(lastMapId, out MapDefinition remembered))
                ShowMap(remembered);

            notice.text = MenuSystem.NoticeText(reason);
            notice.color = MenuSystem.IsError(reason) ? ErrorColor : InfoColor;
            Debug.Log($"[Menu] shown address={lastAddress} notice={reason}");
        }

        private void OnPlayClicked() => PlayRequested?.Invoke(address.text);

        private void OnHostClicked() => HostRequested?.Invoke(ChosenMapId);

        private void OnTrainingClicked() => TrainingRequested?.Invoke(ChosenMapId);

        private void NextMap()
        {
            if (maps != null)
                ShowMap(maps.Next(ChosenMapId));
        }

        private void ShowMap(MapDefinition map)
        {
            chosenMap = map;
            mapLabel.text = MenuSystem.MapText(map != null ? map.DisplayName : null);
        }

        private void OnQuitClicked() => QuitRequested?.Invoke();
    }
}
