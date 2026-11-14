using System.Collections;
using DreamDuelArena.Application;
using DreamDuelArena.Bootstrap;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace DreamDuelArena.Tests
{
    public sealed class PlaygroundTests
    {
        private const string BootstrapPath = "Assets/Game/Scenes/Bootstrap.unity";
        private const string PlaygroundPath = "Assets/Game/Scenes/Playground.unity";

        [UnityTest]
        public IEnumerator PlaygroundSceneStartsALocalSessionOverBootstrap()
        {
#if UNITY_EDITOR
            yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive);
            var root = Object.FindAnyObjectByType<AppLifetimeScope>();
            var entry = root.Container.Resolve<AppEntryPoint>();
            for (int i = 0; i < 120 && entry.Phase == AppPhase.Booting; i++) yield return null;
            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Menu));

            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(PlaygroundPath,
                new LoadSceneParameters(LoadSceneMode.Additive));
            for (int i = 0; i < 60; i++) yield return null;

            var move = Object.FindAnyObjectByType<PlayerMoveComponent>();
            Assert.That(move, Is.Not.Null, "launcher must spawn the Player prefab");
            Assert.That(move.State.Grounded, Is.True);
            var camera = Camera.main;
            Assert.That(camera, Is.Not.Null);
            Assert.That(camera.transform.position.y, Is.EqualTo(move.State.Position.y + PlayerCameraSystem.EyeHeight).Within(0.05f));

            var host = root.Container.Resolve<SessionScopeHost>();
            host.EndSession();
            yield return SceneManager.UnloadSceneAsync(PlaygroundPath);
#else
            yield break;
#endif
        }
    }
}
