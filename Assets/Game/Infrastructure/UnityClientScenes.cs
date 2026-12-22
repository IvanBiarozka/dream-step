using System;
using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Application;

namespace DreamDuelArena.Infrastructure.Content
{
    using Application = UnityEngine.Application;

    /// <summary>
    /// Loads the menu and the arena additively over Bootstrap and finds their views by interface. The arena owns
    /// its NetworkManager, so unloading the arena also closes the connection.
    /// </summary>
    public sealed class UnityClientScenes : IClientScenes
    {
        public const string MenuScene = "Assets/Game/Scenes/Menu.unity";
        public const string ArenaScene = "Assets/Game/Scenes/Spike.unity";

        public async UniTask<IMenuView> LoadMenuAsync(CancellationToken cancellation)
        {
            Scene scene = await LoadAsync(MenuScene);
            Debug.Log("[App] menu loaded");

            return Find<IMenuView>(scene);
        }

        public UniTask UnloadMenuAsync() => UnloadAsync(MenuScene);

        public async UniTask<IMatchSession> LoadArenaAsync(CancellationToken cancellation)
        {
            Scene scene = await LoadAsync(ArenaScene);
            Debug.Log("[App] arena loaded");

            return Find<IMatchSession>(scene);
        }

        public UniTask UnloadArenaAsync() => UnloadAsync(ArenaScene);

        public void Quit()
        {
            Debug.Log("[App] quit");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // Unity cannot cancel a scene load; the caller decides what to do with a scene that arrives late.
        private static async UniTask<Scene> LoadAsync(string path)
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);

            if (operation == null)
                throw new InvalidOperationException("Cannot load scene " + path);

            await operation.ToUniTask();
            Scene scene = SceneManager.GetSceneByPath(path);
            SceneManager.SetActiveScene(scene);

            return scene;
        }

        private static async UniTask UnloadAsync(string path)
        {
            Scene scene = SceneManager.GetSceneByPath(path);

            if (!scene.IsValid() || !scene.isLoaded)
                return;

            AsyncOperation operation = SceneManager.UnloadSceneAsync(scene);

            if (operation != null)
                await operation.ToUniTask();
        }

        private static T Find<T>(Scene scene) where T : class
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                T found = root.GetComponentInChildren<T>(true);

                if (found != null)
                    return found;
            }

            throw new InvalidOperationException($"Scene {scene.path} has no {typeof(T).Name}.");
        }
    }
}
