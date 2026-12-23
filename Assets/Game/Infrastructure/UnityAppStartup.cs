using System;
using System.Threading;
using UnityEngine.SceneManagement;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Application;

namespace DreamDuelArena.Infrastructure.Content
{
    /// <summary>
    /// Boots the process: a server needs no scenes here (its arena runs as its own player), a client starts the
    /// client flow, which loads the menu and later the arena.
    /// </summary>
    public sealed class UnityAppStartup : IAppStartup
    {
        public const string MenuScene = UnityClientScenes.MenuScene;

        public async UniTask<IDisposable> StartAsync(RuntimeMode mode, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();

            if (mode == RuntimeMode.Server)
                return new EmptyLease();

            if (SceneManager.GetSceneByPath(MenuScene).isLoaded)
                throw new InvalidOperationException("Menu is already loaded outside the application boot.");

            ClientLaunch launch = ClientLaunch.Parse(Environment.GetCommandLineArgs());
            SettingsService settings = new SettingsService(LocalSettingsStore.ForPlayer());
            settings.Load();
            ClientFlow flow = new ClientFlow(new UnityClientScenes(), launch, settings);

            try
            {
                // Unity cannot cancel a scene load. The entry point releases the returned flow if cancellation
                // happened while loading.
                await flow.StartAsync(cancellation);
            }
            catch
            {
                flow.Dispose();
                throw;
            }

            return flow;
        }

        private sealed class EmptyLease : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}
