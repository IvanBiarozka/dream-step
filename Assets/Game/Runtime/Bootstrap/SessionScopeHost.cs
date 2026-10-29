using System;

namespace DreamDuelArena.Bootstrap
{
    public sealed class SessionScopeHost : IDisposable
    {
        private readonly AppLifetimeScope app;
        private SessionLifetimeScope session;
        private bool disposed;
        public SessionScopeHost(AppLifetimeScope app) { this.app = app; }
        public SessionLifetimeScope BeginSession()
        {
            if (disposed) throw new ObjectDisposedException(nameof(SessionScopeHost));
            if (app.Container == null) throw new ObjectDisposedException(nameof(AppLifetimeScope));
            if (session != null) throw new InvalidOperationException("A session is already active.");
            return session = app.CreateChild<SessionLifetimeScope>(childScopeName: "SessionScope");
        }
        public void EndSession()
        {
            var previous = session;
            session = null;
            if (previous == null) return;
            previous.CloseMatch();
            previous.Dispose();
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            EndSession();
        }
    }
}
