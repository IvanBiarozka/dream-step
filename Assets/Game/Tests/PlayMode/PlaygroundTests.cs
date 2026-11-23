using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using DreamDuelArena.Application;
using DreamDuelArena.Bootstrap;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using VContainer;

namespace DreamDuelArena.Tests
{
    public sealed class PlaygroundTests
    {
        private const string BootstrapPath = "Assets/Game/Scenes/Bootstrap.unity";
        private const string PlaygroundPath = "Assets/Game/Scenes/Playground.unity";
        private const int BootFrameLimit = 120;
        private const int SettleFrames = 60;
        private const float SettleSeconds = 3f;

        [UnityTest]
        public IEnumerator PlaygroundSceneStartsALocalSessionOverBootstrap()
        {
#if UNITY_EDITOR
            yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive);

            AppLifetimeScope root = Object.FindAnyObjectByType<AppLifetimeScope>();
            AppEntryPoint entry = root.Container.Resolve<AppEntryPoint>();

            for (int i = 0; i < BootFrameLimit && entry.Phase == AppPhase.Booting; i++)
                yield return null;

            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Menu));

            LoadSceneParameters parameters = new LoadSceneParameters(LoadSceneMode.Additive);
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                PlaygroundPath,
                parameters);

            for (int i = 0; i < SettleFrames; i++)
                yield return null;

            PlayerMoveComponent move = Object.FindAnyObjectByType<PlayerMoveComponent>();
            Assert.That(move, Is.Not.Null, "launcher must spawn the Player prefab");

            // Ticks follow real time, so a headless run with very short frames needs real time, not frames.
            float deadline = Time.realtimeSinceStartup + SettleSeconds;

            while (!move.State.Grounded && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.That(move.State.Grounded, Is.True);

            Camera camera = Camera.main;
            Assert.That(camera, Is.Not.Null);

            float expectedEyeY = move.State.Position.y + PlayerCameraSystem.EyeHeight;
            Assert.That(camera.transform.position.y, Is.EqualTo(expectedEyeY).Within(0.05f));

            SessionScopeHost host = root.Container.Resolve<SessionScopeHost>();
            host.EndSession();

            yield return SceneManager.UnloadSceneAsync(PlaygroundPath);
#else
            yield break;
#endif
        }
    }
}
