using System;

namespace DreamDuelArena.Bootstrap
{
    /// <summary>Owns the single active session scope under the application scope.</summary>
    public sealed class SessionScopeHost : IDisposable
    {
        private readonly AppLifetimeScope app;
        private SessionLifetimeScope session;
        private bool isDisposed;

        public SessionScopeHost(AppLifetimeScope app)
        {
            this.app = app;
        }

        public SessionLifetimeScope BeginSession()
        {
            if (isDisposed)
                throw new ObjectDisposedException(nameof(SessionScopeHost));

            if (app.Container == null)
                throw new ObjectDisposedException(nameof(AppLifetimeScope));

            if (session != null)
                throw new InvalidOperationException("A session is already active.");

            session = app.CreateChild<SessionLifetimeScope>(childScopeName: "SessionScope");
            return session;
        }

        public void EndSession()
        {
            SessionLifetimeScope previous = session;
            session = null;

            if (previous == null)
                return;

            previous.CloseMatch();
            previous.Dispose();
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;
            EndSession();
        }
    }
}
