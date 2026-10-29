using System;
using System.Threading;

namespace DreamDuelArena.Application
{
    public sealed class ScopeLifetime : IDisposable
    {
        private readonly CancellationTokenSource cancellation = new CancellationTokenSource();
        private bool disposed;
        public CancellationToken Token { get; }
        public ScopeLifetime() { Token = cancellation.Token; }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try { cancellation.Cancel(); }
            finally { cancellation.Dispose(); }
        }
    }
}
