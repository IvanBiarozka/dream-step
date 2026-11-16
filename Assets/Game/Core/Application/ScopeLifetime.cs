using System;
using System.Threading;

namespace DreamDuelArena.Application
{
    /// <summary>Cancels its token when the owning DI scope is disposed.</summary>
    public sealed class ScopeLifetime : IDisposable
    {
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private bool isDisposed;

        public CancellationToken Token { get; }

        public ScopeLifetime()
        {
            Token = cancellation.Token;
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;

            try
            {
                cancellation.Cancel();
            }
            finally
            {
                cancellation.Dispose();
            }
        }
    }
}
