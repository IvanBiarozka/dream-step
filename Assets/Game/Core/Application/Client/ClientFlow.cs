using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace DreamDuelArena.Application
{
    /// <summary>
    /// The client's way through the game: menu, arena with one session, back to the menu with the reason. Only one
    /// scene change runs at a time; requests during a change are ignored. Disposing unloads whatever is loaded.
    /// </summary>
    public sealed class ClientFlow : IDisposable
    {
        private readonly IClientScenes scenes;
        private readonly ClientLaunch launch;
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private readonly SettingsService saved;
        private readonly ClientSettings settings;
        private IMenuView menu;
        private IMatchSession session;
        private string address;
        private bool isBusy;
        private bool isDisposed;

        public ClientFlowState State { get; private set; } = ClientFlowState.Starting;
        public ClientNotice LastNotice { get; private set; }
        public ClientSettings Settings => settings;

        public ClientFlow(IClientScenes scenes, ClientLaunch launch, SettingsService saved)
        {
            this.saved = saved;
            settings = saved.Settings;
            address = saved.LastAddress;
            this.scenes = scenes;
            this.launch = launch;
        }

        public async UniTask StartAsync(CancellationToken cancellation)
        {
            await OpenMenuAsync(ClientNotice.None, cancellation);

            if (launch.HasConnect)
                Play(launch.ConnectTo);
            else if (launch.HasTraining)
                OnTrainingRequested(launch.TrainOn);
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;
            saved.Dispose();
            State = ClientFlowState.Stopped;
            lifetime.Cancel();
            lifetime.Dispose();
            DetachMenu();
            DetachSession();
            scenes.UnloadArenaAsync().Forget();
            scenes.UnloadMenuAsync().Forget();
        }

        private void Play(string text)
        {
            if (isBusy || isDisposed)
                return;

            if (!ServerAddress.TryParse(text, out ServerAddress target))
            {
                LastNotice = ClientNotice.InvalidAddress;
                menu?.Show(text, saved.LastMapId, ClientNotice.InvalidAddress);
                return;
            }

            address = text.Trim();
            saved.RememberAddress(address);
            EnterArenaAsync(target, ArenaMode.Join, null).Forget();
        }

        private void OnPlayRequested(string text) => Play(text);

        private void OnHostRequested(string mapId)
        {
            if (isBusy || isDisposed)
                return;

            saved.RememberMap(mapId);
            ServerAddress local = new ServerAddress(ServerAddress.LocalHost, ServerAddress.DefaultPort);
            EnterArenaAsync(local, ArenaMode.Host, mapId).Forget();
        }

        private void OnTrainingRequested(string mapId)
        {
            if (isBusy || isDisposed)
                return;

            saved.RememberMap(mapId);
            EnterArenaAsync(default, ArenaMode.Training, mapId).Forget();
        }

        private void OnQuitRequested() => scenes.Quit();

        private void OnSessionEnded(ClientNotice notice) => ReturnToMenuAsync(notice).Forget();

        private async UniTaskVoid EnterArenaAsync(ServerAddress target, ArenaMode mode, string mapId)
        {
            isBusy = true;
            State = ClientFlowState.Loading;
            DetachMenu();
            await scenes.UnloadMenuAsync();
            IMatchSession loaded = await scenes.LoadArenaAsync(lifetime.Token);

            if (isDisposed)
                return;

            session = loaded;
            session.Ended += OnSessionEnded;
            session.UseSettings(settings);
            State = ClientFlowState.Arena;
            isBusy = false;

            if (mode == ArenaMode.Host)
                session.Host(target.Port, mapId);
            else if (mode == ArenaMode.Training)
                session.Train(mapId);
            else
                session.Connect(target);
        }

        private async UniTaskVoid ReturnToMenuAsync(ClientNotice notice)
        {
            if (isBusy || isDisposed)
                return;

            isBusy = true;
            State = ClientFlowState.Loading;
            DetachSession();
            await scenes.UnloadArenaAsync();
            await OpenMenuAsync(notice, lifetime.Token);
            isBusy = false;
        }

        private async UniTask OpenMenuAsync(ClientNotice notice, CancellationToken cancellation)
        {
            IMenuView loaded = await scenes.LoadMenuAsync(cancellation);

            if (isDisposed)
                return;

            menu = loaded;
            menu.PlayRequested += OnPlayRequested;
            menu.HostRequested += OnHostRequested;
            menu.TrainingRequested += OnTrainingRequested;
            menu.QuitRequested += OnQuitRequested;
            menu.UseSettings(settings);
            LastNotice = notice;
            State = ClientFlowState.Menu;
            menu.Show(address, saved.LastMapId, notice);
        }

        private void DetachMenu()
        {
            if (menu == null)
                return;

            menu.PlayRequested -= OnPlayRequested;
            menu.HostRequested -= OnHostRequested;
            menu.TrainingRequested -= OnTrainingRequested;
            menu.QuitRequested -= OnQuitRequested;
            menu = null;
        }

        private void DetachSession()
        {
            if (session == null)
                return;

            session.Ended -= OnSessionEnded;
            session = null;
        }
    }
}
