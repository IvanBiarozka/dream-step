using System.Collections;
using DreamDuelArena.Application;
using DreamDuelArena.Bootstrap;
using DreamDuelArena.Loop;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace DreamDuelArena.Tests
{
    public sealed class BootstrapTests
    {
        private const string BootstrapPath = "Assets/Game/Content/Scenes/Bootstrap/Bootstrap.unity";
        private const string MenuPath = "Assets/Game/Content/Scenes/Menu/Menu.unity";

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
