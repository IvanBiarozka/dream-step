using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Application;
using DreamDuelArena.Loop;
using VContainer.Unity;

namespace DreamDuelArena.Bootstrap
{
    /// <summary>The only application ITickable: runs startup once, then drives the frame loop.</summary>
    public sealed class AppEntryPoint : IAsyncStartable, ITickable, IDisposable
    {
        private readonly IAppStartup startup;
        private readonly AppLoop loop;
        private readonly IFrameClock clock;
        private readonly RuntimeMode mode;
        private readonly CancellationTokenSource lifetime = new CancellationTokenSource();
        private IDisposable startupLease;
        private bool isStarted;
        private bool isDisposed;

        public AppPhase Phase { get; private set; } = AppPhase.Booting;
        public Exception Failure { get; private set; }

        public AppEntryPoint(IAppStartup startup, AppLoop loop, IFrameClock clock, RuntimeMode mode)
        {
            this.startup = startup;
            this.loop = loop;
            this.clock = clock;
            this.mode = mode;
        }

        public async UniTask StartAsync(CancellationToken cancellation = default)
        {
            if (isStarted || isDisposed)
                return;

            isStarted = true;

            using CancellationTokenSource linked =
                CancellationTokenSource.CreateLinkedTokenSource(cancellation, lifetime.Token);

            try
            {
                linked.Token.ThrowIfCancellationRequested();
                IDisposable lease = await startup.StartAsync(mode, linked.Token);

                // A scene load may finish after cancellation; ownership must still be released.
                if (linked.IsCancellationRequested || isDisposed)
                {
                    lease?.Dispose();
                    Phase = AppPhase.Stopped;
                    return;
                }

                startupLease = lease;
                Phase = mode == RuntimeMode.Server ? AppPhase.ServerReady : AppPhase.Menu;
            }
            catch (OperationCanceledException) when (linked.IsCancellationRequested)
            {
                Phase = AppPhase.Stopped;
            }
            catch (Exception error)
            {
                if (isDisposed || linked.IsCancellationRequested)
                {
                    Phase = AppPhase.Stopped;
                    return;
                }

                Failure = error;
                Phase = AppPhase.Failed;
                throw; // VContainer observes/logs the async entry point failure.
            }
        }

        public void Tick()
        {
            if (Phase == AppPhase.Menu || Phase == AppPhase.ServerReady)
                loop.Tick(clock.DeltaTime);
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;
            Phase = AppPhase.Stopped;

            try
            {
                lifetime.Cancel();
            }
            finally
            {
                ReleaseStartupLease();
            }
        }

        private void ReleaseStartupLease()
        {
            try
            {
                startupLease?.Dispose();
            }
            finally
            {
                startupLease = null;
                lifetime.Dispose();
            }
        }
    }
}
