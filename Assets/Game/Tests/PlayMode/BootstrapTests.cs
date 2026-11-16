using System.Collections;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Application;
using DreamDuelArena.Bootstrap;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Infrastructure.Content;
using DreamDuelArena.Loop;
using NUnit.Framework;
using VContainer;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Tests
{
    public sealed class BootstrapTests
    {
        private const string BootstrapPath = "Assets/Game/Scenes/Bootstrap.unity";
        private const string MenuPath = "Assets/Game/Scenes/Menu.unity";
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";
        private const int MaxWaitFrames = 120;

        [UnityTest]
        public IEnumerator ServerStartupUsesTheEntryPointWithoutLoadingMenu()
        {
            using AppEntryPoint entry = new AppEntryPoint(
                new UnityAppStartup(),
                new AppLoop(),
                new UnityFrameClock(),
                RuntimeMode.Server);

            yield return entry.StartAsync().ToCoroutine();

            Assert.That(entry.Phase, Is.EqualTo(AppPhase.ServerReady));
            Assert.That(SceneManager.GetSceneByPath(MenuPath).isLoaded, Is.False);
        }

        [UnityTest]
        public IEnumerator DisposingDuringSceneLoadReleasesTheLateMenu()
        {
            AppEntryPoint entry = new AppEntryPoint(
                new UnityAppStartup(),
                new AppLoop(),
                new UnityFrameClock(),
                RuntimeMode.Client);
            UniTask boot = entry.StartAsync();

            entry.Dispose();
            yield return boot.ToCoroutine();

            for (int i = 0; i < MaxWaitFrames && SceneManager.GetSceneByPath(MenuPath).isLoaded; i++)
                yield return null;

            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Stopped));
            Assert.That(SceneManager.GetSceneByPath(MenuPath).isLoaded, Is.False);
        }

        [UnityTest]
        public IEnumerator LoadingBootstrapTwiceKeepsOneRootAndOneEntryPoint()
        {
            yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive);

            AppLifetimeScope root = Object.FindAnyObjectByType<AppLifetimeScope>();
            Assert.That(root, Is.Not.Null);

            AppEntryPoint entry = root.Container.Resolve<AppEntryPoint>();

            for (int i = 0; i < MaxWaitFrames && entry.Phase == AppPhase.Booting; i++)
                yield return null;

            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Menu));
            Assert.That(SceneManager.GetSceneByPath(MenuPath).isLoaded, Is.True);

            yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive);
            yield return null;

            Assert.That(Object.FindObjectsByType<AppLifetimeScope>().Length, Is.EqualTo(1));
            Assert.That(root.Container.Resolve<AppEntryPoint>(), Is.SameAs(entry));
        }

        [UnityTest]
        public IEnumerator EndingSessionCancelsBothScopesAndRemovesTheirSystemsImmediately()
        {
            yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive);

            AppLifetimeScope root = Object.FindAnyObjectByType<AppLifetimeScope>();
            AppEntryPoint entry = root.Container.Resolve<AppEntryPoint>();

            for (int i = 0; i < MaxWaitFrames && entry.Phase == AppPhase.Booting; i++)
                yield return null;

            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Menu));

            SessionScopeHost host = root.Container.Resolve<SessionScopeHost>();
            SessionLifetimeScope session = host.BeginSession();
            MatchLifetimeScope match = session.CreateMatch();
            CancellationToken sessionToken = session.Container.Resolve<ScopeLifetime>().Token;
            CancellationToken matchToken = match.Container.Resolve<ScopeLifetime>().Token;
            Counter system = new Counter();
            match.Container.Resolve<FrameSystemGroup>().Add(system);

            entry.Tick();
            int before = system.Count;
            Assert.That(before, Is.GreaterThan(0));

            host.EndSession();
            entry.Tick();

            Assert.That(system.Count, Is.EqualTo(before));
            Assert.That(sessionToken.IsCancellationRequested, Is.True);
            Assert.That(matchToken.IsCancellationRequested, Is.True);

            SessionLifetimeScope next = host.BeginSession();
            Assert.That(next.Container.Resolve<ScopeLifetime>().Token.IsCancellationRequested, Is.False);
        }

        [UnityTest]
        public IEnumerator MatchScopeRunsInputCollectionFromTheSingleApplicationFrame()
        {
            yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive);

            AppLifetimeScope root = Object.FindAnyObjectByType<AppLifetimeScope>();
            AppEntryPoint entry = root.Container.Resolve<AppEntryPoint>();

            for (int i = 0; i < MaxWaitFrames && entry.Phase == AppPhase.Booting; i++)
                yield return null;

            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Menu));

            SessionScopeHost host = root.Container.Resolve<SessionScopeHost>();
            MatchLifetimeScope match = host.BeginSession().CreateMatch();
            PlayerEntityFactory factory = match.Container.Resolve<PlayerEntityFactory>();
            GameObject template = new GameObject("PlayerTemplate");
            template.AddComponent<PlayerInputComponent>();

            InputActionAsset controls = LoadControls();
            Assert.That(controls, Is.Not.Null);

            PlayerEntityFactory.SpawnedPlayer player = factory.Spawn(template, new EntityId(1), true, controls);
            InputCollectSystem system = match.Container.Resolve<InputCollectSystem>();
            PlayerInputComponent input = player.GameObject.GetComponent<PlayerInputComponent>();

            system.SetContext(InputContext.Disabled);

            // The context is applied only by the frame pass.
            Assert.That(input.Buffer.Context, Is.EqualTo(InputContext.Gameplay));

            entry.Tick();

            Assert.That(input.Buffer.Context, Is.EqualTo(InputContext.Disabled));

            GameObject spawned = player.GameObject;
            host.EndSession();
            Object.Destroy(template);
            yield return null;

            Assert.That(spawned == null, Is.True, "ending the match scope despawns its players");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (AppLifetimeScope root in Object.FindObjectsByType<AppLifetimeScope>())
                Object.Destroy(root.gameObject);

            yield return null;

            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                Scene scene = SceneManager.GetSceneAt(i);

                if ((scene.path == BootstrapPath || scene.path == MenuPath) && scene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(scene);
            }

            yield return null;
        }

        private static InputActionAsset LoadControls()
        {
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
#else
            return null;
#endif
        }

        private sealed class Counter : IFrameSystem
        {
            public int Count;

            public void TickFrame(float deltaTime) => Count++;
        }
    }
}
