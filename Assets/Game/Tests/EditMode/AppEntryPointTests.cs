using System;
using System.Collections;
using System.Threading;
using UnityEngine.TestTools;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Application;
using DreamDuelArena.Bootstrap;
using DreamDuelArena.Loop;
using NUnit.Framework;

namespace DreamDuelArena.Tests
{
    public sealed class AppEntryPointTests
    {
        private const float FrameSeconds = 0.016f;

        [UnityTest]
        public IEnumerator FramesWaitForStartupAndRepeatedStartDoesNotInitializeTwice() =>
            UniTask.ToCoroutine(async () =>
            {
                ControlledStartup startup = new ControlledStartup();
                AppLoop loop = new AppLoop();
                Counter frames = new Counter();
                using IDisposable registration = loop.Register(frames);
                using AppEntryPoint entry = new AppEntryPoint(startup, loop, new Clock(), RuntimeMode.Client);

                UniTask pending = entry.StartAsync();
                await entry.StartAsync();
                entry.Tick();

                Assert.That(frames.Count, Is.Zero);
                Assert.That(startup.Calls, Is.EqualTo(1));

                startup.Completion.TrySetResult(new Lease());
                await pending;
                entry.Tick();

                Assert.That(entry.Phase, Is.EqualTo(AppPhase.Menu));
                Assert.That(frames.Count, Is.EqualTo(1));
            });

        [UnityTest]
        public IEnumerator DisposeDuringStartupReleasesLateResourcesAndNeverStartsFrames() =>
            UniTask.ToCoroutine(async () =>
            {
                ControlledStartup startup = new ControlledStartup();
                AppLoop loop = new AppLoop();
                Counter frames = new Counter();
                using IDisposable registration = loop.Register(frames);
                AppEntryPoint entry = new AppEntryPoint(startup, loop, new Clock(), RuntimeMode.Client);

                UniTask pending = entry.StartAsync();
                entry.Dispose();
                Lease lease = new Lease();
                startup.Completion.TrySetResult(lease);
                await pending;
                entry.Tick();

                Assert.That(startup.Cancellation.IsCancellationRequested, Is.True);
                Assert.That(entry.Phase, Is.EqualTo(AppPhase.Stopped));
                Assert.That(lease.Disposals, Is.EqualTo(1));
                Assert.That(frames.Count, Is.Zero);
            });

        [UnityTest]
        public IEnumerator StartupFailureRemainsObservableAndStopsFrames() => UniTask.ToCoroutine(async () =>
        {
            ControlledStartup startup = new ControlledStartup();
            AppLoop loop = new AppLoop();
            Counter frames = new Counter();
            using IDisposable registration = loop.Register(frames);
            using AppEntryPoint entry = new AppEntryPoint(startup, loop, new Clock(), RuntimeMode.Client);

            UniTask pending = entry.StartAsync();
            InvalidOperationException error = new InvalidOperationException("load failed");
            startup.Completion.TrySetException(error);

            try
            {
                await pending;
                Assert.Fail("Startup failure was swallowed");
            }
            catch (InvalidOperationException)
            {
            }

            entry.Tick();

            Assert.That(entry.Failure, Is.SameAs(error));
            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Failed));
            Assert.That(frames.Count, Is.Zero);
        });

        [UnityTest]
        public IEnumerator ServerBecomesReadyAndDisposeReleasesItsStartupLeaseOnce() =>
            UniTask.ToCoroutine(async () =>
            {
                ControlledStartup startup = new ControlledStartup();
                Lease lease = new Lease();
                AppEntryPoint entry = new AppEntryPoint(startup, new AppLoop(), new Clock(), RuntimeMode.Server);

                UniTask pending = entry.StartAsync();
                startup.Completion.TrySetResult(lease);
                await pending;

                Assert.That(startup.Mode, Is.EqualTo(RuntimeMode.Server));
                Assert.That(entry.Phase, Is.EqualTo(AppPhase.ServerReady));

                entry.Dispose();
                entry.Dispose();

                Assert.That(lease.Disposals, Is.EqualTo(1));
            });

        [UnityTest]
        public IEnumerator CancellationBeforeStartDoesNotLoadResources() => UniTask.ToCoroutine(async () =>
        {
            ControlledStartup startup = new ControlledStartup();
            using CancellationTokenSource cancellation = new CancellationTokenSource();
            cancellation.Cancel();
            using AppEntryPoint entry = new AppEntryPoint(startup, new AppLoop(), new Clock(), RuntimeMode.Client);

            await entry.StartAsync(cancellation.Token);

            Assert.That(startup.Calls, Is.Zero);
            Assert.That(entry.Phase, Is.EqualTo(AppPhase.Stopped));
        });

        [UnityTest]
        public IEnumerator LateFailureAfterDisposalDoesNotRestartOrFailStoppedApplication() =>
            UniTask.ToCoroutine(async () =>
            {
                ControlledStartup startup = new ControlledStartup();
                AppEntryPoint entry = new AppEntryPoint(startup, new AppLoop(), new Clock(), RuntimeMode.Client);

                UniTask pending = entry.StartAsync();
                entry.Dispose();
                startup.Completion.TrySetException(new InvalidOperationException("late load failure"));
                await pending;

                Assert.That(entry.Phase, Is.EqualTo(AppPhase.Stopped));
            });

        private sealed class ControlledStartup : IAppStartup
        {
            public readonly UniTaskCompletionSource<IDisposable> Completion =
                new UniTaskCompletionSource<IDisposable>();

            public int Calls;
            public RuntimeMode Mode;
            public CancellationToken Cancellation;

            public UniTask<IDisposable> StartAsync(RuntimeMode mode, CancellationToken cancellation)
            {
                Calls++;
                Mode = mode;
                Cancellation = cancellation;
                return Completion.Task;
            }
        }

        private sealed class Clock : IFrameClock
        {
            public float DeltaTime => FrameSeconds;
        }

        private sealed class Counter : IFrameSystem
        {
            public int Count;

            public void TickFrame(float deltaTime)
            {
                Count++;
            }
        }

        private sealed class Lease : IDisposable
        {
            public int Disposals;

            public void Dispose()
            {
                Disposals++;
            }
        }
    }
}
