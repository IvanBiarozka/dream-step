using System;
using System.Collections.Generic;
using DreamDuelArena.Loop;
using NUnit.Framework;

namespace DreamDuelArena.Tests
{
    public sealed class AppLoopTests
    {
        private const float FrameSeconds = 0.016f;

        [Test]
        public void RegisteredSystemsRunInOrderAndRemovedSystemStopsImmediately()
        {
            List<string> calls = new List<string>();
            AppLoop loop = new AppLoop();
            IDisposable later = null;

            void RunInputAndRemoveLater()
            {
                calls.Add("input");
                later.Dispose();
            }

            loop.Register(new CallbackSystem(RunInputAndRemoveLater));
            later = loop.Register(new CallbackSystem(() => calls.Add("removed")));
            loop.Register(new CallbackSystem(() => calls.Add("view")));

            loop.Tick(FrameSeconds);

            Assert.That(calls, Is.EqualTo(new[] { "input", "view" }));
        }

        [Test]
        public void ScopeDisposalRemovesAllOfItsSystemsWithoutRemovingOtherScopes()
        {
            List<string> calls = new List<string>();
            AppLoop loop = new AppLoop();
            using IDisposable persistent = loop.Register(new CallbackSystem(() => calls.Add("app")));
            FrameSystemGroup group = new FrameSystemGroup(loop);
            group.Add(new CallbackSystem(() => calls.Add("session")));

            loop.Tick(FrameSeconds);
            group.Dispose();
            group.Dispose();
            loop.Tick(FrameSeconds);

            Assert.That(calls, Is.EqualTo(new[] { "app", "session", "app" }));
            Assert.Throws<ObjectDisposedException>(() => group.Add(new CallbackSystem(DoNothing)));
        }

        [Test]
        public void SystemAddedDuringDispatchStartsOnTheNextFrame()
        {
            int count = 0;
            AppLoop loop = new AppLoop();
            CallbackSystem later = new CallbackSystem(() => count++);
            IDisposable initial = null;

            void DisposeInitialAndRegisterLater()
            {
                initial.Dispose();
                loop.Register(later);
            }

            initial = loop.Register(new CallbackSystem(DisposeInitialAndRegisterLater));

            loop.Tick(FrameSeconds);
            Assert.That(count, Is.Zero);

            loop.Tick(FrameSeconds);
            Assert.That(count, Is.EqualTo(1));
        }

        private static void DoNothing()
        {
        }

        private sealed class CallbackSystem : IFrameSystem
        {
            private readonly Action callback;

            public CallbackSystem(Action callback)
            {
                this.callback = callback;
            }

            public void TickFrame(float deltaTime) => callback();
        }
    }
}
