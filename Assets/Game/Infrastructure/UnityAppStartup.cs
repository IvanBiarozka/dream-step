using System;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Application;

namespace DreamDuelArena.Infrastructure.Content
{
    /// <summary>Initial scene boot. Network/content services replace this seam in T07/T13.</summary>
    public sealed class UnityAppStartup : IAppStartup
    {
        public const string MenuScene = "Assets/Game/Scenes/Menu.unity";

        public async UniTask<IDisposable> StartAsync(RuntimeMode mode, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();

            if (mode == RuntimeMode.Server)
                return new EmptyLease();

            if (SceneManager.GetSceneByPath(MenuScene).isLoaded)
                throw new InvalidOperationException("Menu is already loaded outside the application boot.");

            AsyncOperation operation = SceneManager.LoadSceneAsync(MenuScene, LoadSceneMode.Additive);

            if (operation == null)
                throw new InvalidOperationException("Cannot load Menu scene.");

            // Unity cannot cancel a scene load. Wait for ownership, then let the entry point
            // release the returned lease if cancellation happened while loading.
            await operation.ToUniTask();
            return new SceneLease(SceneManager.GetSceneByPath(MenuScene));
        }

        private sealed class SceneLease : IDisposable
        {
            private Scene scene;

            public SceneLease(Scene scene)
            {
                this.scene = scene;
            }

            public void Dispose()
            {
                if (scene.IsValid() && scene.isLoaded)
                    SceneManager.UnloadSceneAsync(scene);

                scene = default;
            }
        }

        private sealed class EmptyLease : IDisposable
        {
            public void Dispose()
            {
            }
        }
    }
}
