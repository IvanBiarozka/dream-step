using System;
using System.Collections.Generic;
using DreamDuelArena.Loop;
using NUnit.Framework;

namespace DreamDuelArena.Tests
{
    public sealed class AppLoopTests
    {
        [Test]
        public void RegisteredSystemsRunInOrderAndRemovedSystemStopsImmediately()
        {
            var calls = new List<string>();
            var loop = new AppLoop();
            IDisposable later = null;
            loop.Register(new CallbackSystem(() => { calls.Add("input"); later.Dispose(); }));
            later = loop.Register(new CallbackSystem(() => calls.Add("removed")));
            loop.Register(new CallbackSystem(() => calls.Add("view")));
            loop.Tick(0.016f);
            Assert.That(calls, Is.EqualTo(new[] { "input", "view" }));
        }

        [Test]
        public void ScopeDisposalRemovesAllOfItsSystemsWithoutRemovingOtherScopes()
        {
            var calls = new List<string>();
            var loop = new AppLoop();
            using var persistent = loop.Register(new CallbackSystem(() => calls.Add("app")));
            var group = new FrameSystemGroup(loop);
            group.Add(new CallbackSystem(() => calls.Add("session")));
            loop.Tick(0.016f);
            group.Dispose();
            group.Dispose();
            loop.Tick(0.016f);
            Assert.That(calls, Is.EqualTo(new[] { "app", "session", "app" }));
            Assert.Throws<ObjectDisposedException>(() => group.Add(new CallbackSystem(() => { })));
        }

        [Test]
        public void SystemAddedDuringDispatchStartsOnTheNextFrame()
        {
            int count = 0;
            var loop = new AppLoop();
            var later = new CallbackSystem(() => count++);
            IDisposable initial = null;
            initial = loop.Register(new CallbackSystem(() => { initial.Dispose(); loop.Register(later); }));
            loop.Tick(0.016f);
            Assert.That(count, Is.Zero);
            loop.Tick(0.016f);
            Assert.That(count, Is.EqualTo(1));
        }

        private sealed class CallbackSystem : IFrameSystem
        {
            private readonly Action callback;
            public CallbackSystem(Action callback) { this.callback = callback; }
            public void TickFrame(float deltaTime) { callback(); }
        }
    }
}
