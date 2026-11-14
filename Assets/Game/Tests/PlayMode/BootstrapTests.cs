using System.Collections;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Application;
using DreamDuelArena.Bootstrap;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Loop;
using DreamDuelArena.Infrastructure.Content;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;
using VContainer;

namespace DreamDuelArena.Tests
{
    public sealed class BootstrapTests
    {
        private const string BootstrapPath = "Assets/Game/Scenes/Bootstrap.unity";
        private const string MenuPath = "Assets/Game/Scenes/Menu.unity";

        [UnityTest]
        public IEnumerator ServerStartupUsesTheEntryPointWithoutLoadingMenu()
        {
            using var entry = new AppEntryPoint(new UnityAppStartup(), new AppLoop(),
                new UnityFrameClock(), RuntimeMode.Server);
            yield return entry.StartAsync().ToCoroutine();
            Assert.That(entry.Phase, Is.EqualTo(AppPhase.ServerReady));
            Assert.That(SceneManager.GetSceneByPath(MenuPath).isLoaded, Is.False);
        }

        [UnityTest]
        public IEnumerator DisposingDuringSceneLoadReleasesTheLateMenu()
        {
            var entry = new AppEntryPoint(new UnityAppStartup(), new AppLoop(),
                new UnityFrameClock(), RuntimeMode.Client);
            var boot = entry.StartAsync();
            entry.Dispose();
            yield return boot.ToCoroutine();
            for (int i = 0; i < 120 && SceneManager.GetSceneByPath(MenuPath).isLoaded; i++)
                yield return null;
            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Stopped));
            Assert.That(SceneManager.GetSceneByPath(MenuPath).isLoaded, Is.False);
        }

        [UnityTest]
        public IEnumerator LoadingBootstrapTwiceKeepsOneRootAndOneEntryPoint()
        {
            yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive);
            var root = Object.FindAnyObjectByType<AppLifetimeScope>();
            Assert.That(root, Is.Not.Null);
            var entry = root.Container.Resolve<AppEntryPoint>();
            for (int i = 0; i < 120 && entry.Phase == AppPhase.Booting; i++) yield return null;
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
            var root = Object.FindAnyObjectByType<AppLifetimeScope>();
            var entry = root.Container.Resolve<AppEntryPoint>();
            for (int i = 0; i < 120 && entry.Phase == AppPhase.Booting; i++) yield return null;
            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Menu));
            var host = root.Container.Resolve<SessionScopeHost>();
            var session = host.BeginSession();
            var match = session.CreateMatch();
            var sessionToken = session.Container.Resolve<ScopeLifetime>().Token;
            var matchToken = match.Container.Resolve<ScopeLifetime>().Token;
            var system = new Counter();
            match.Container.Resolve<FrameSystemGroup>().Add(system);
            entry.Tick();
            int before = system.Count;
            Assert.That(before, Is.GreaterThan(0));
            host.EndSession();
            entry.Tick();
            Assert.That(system.Count, Is.EqualTo(before));
            Assert.That(sessionToken.IsCancellationRequested, Is.True);
            Assert.That(matchToken.IsCancellationRequested, Is.True);
            var next = host.BeginSession();
            Assert.That(next.Container.Resolve<ScopeLifetime>().Token.IsCancellationRequested, Is.False);
        }

        [UnityTest]
        public IEnumerator MatchScopeRunsInputCollectionFromTheSingleApplicationFrame()
        {
            yield return SceneManager.LoadSceneAsync(BootstrapPath, LoadSceneMode.Additive);
            var root = Object.FindAnyObjectByType<AppLifetimeScope>();
            var entry = root.Container.Resolve<AppEntryPoint>();
            for (int i = 0; i < 120 && entry.Phase == AppPhase.Booting; i++) yield return null;
            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Menu));
            var host = root.Container.Resolve<SessionScopeHost>();
            var match = host.BeginSession().CreateMatch();
            var factory = match.Container.Resolve<PlayerEntityFactory>();
            var template = new GameObject("PlayerTemplate");
            template.AddComponent<PlayerInputComponent>();
#if UNITY_EDITOR
            var controls = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions");
#else
            InputActionAsset controls = null;
#endif
            Assert.That(controls, Is.Not.Null);
            var player = factory.Spawn(template, new EntityId(1), true, controls);
            var system = match.Container.Resolve<InputCollectSystem>();
            var input = player.GameObject.GetComponent<PlayerInputComponent>();
            system.SetContext(InputContext.Disabled);
            Assert.That(input.Buffer.Context, Is.EqualTo(InputContext.Gameplay)); // applied only by the frame pass
            entry.Tick();
            Assert.That(input.Buffer.Context, Is.EqualTo(InputContext.Disabled));
            var spawned = player.GameObject;
            host.EndSession();
            Object.Destroy(template);
            yield return null;
            Assert.That(spawned == null, Is.True, "ending the match scope despawns its players");
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            foreach (var root in Object.FindObjectsByType<AppLifetimeScope>())
                Object.Destroy(root.gameObject);
            yield return null;
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var scene = SceneManager.GetSceneAt(i);
                if ((scene.path == BootstrapPath || scene.path == MenuPath) && scene.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(scene);
            }
            yield return null;
        }
        private sealed class Counter : IFrameSystem
        {
            public int Count;
            public void TickFrame(float deltaTime) { Count++; }
        }
    }
}
