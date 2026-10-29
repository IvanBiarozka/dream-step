using System;
using DreamDuelArena.Application;
using DreamDuelArena.Loop;
using VContainer;
using VContainer.Unity;

namespace DreamDuelArena.Bootstrap
{
    public sealed class SessionLifetimeScope : LifetimeScope
    {
        private MatchLifetimeScope match;
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<ScopeLifetime>(Lifetime.Scoped);
            builder.Register<FrameSystemGroup>(Lifetime.Scoped);
            builder.RegisterBuildCallback(container =>
            {
                container.Resolve<ScopeLifetime>();
                container.Resolve<FrameSystemGroup>();
            });
        }
        public MatchLifetimeScope CreateMatch()
        {
            if (Container == null) throw new ObjectDisposedException(nameof(SessionLifetimeScope));
            if (match != null) throw new InvalidOperationException("A match is already active.");
            return match = CreateChild<MatchLifetimeScope>(childScopeName: "MatchScope");
        }
        public void CloseMatch()
        {
            var previous = match;
            match = null;
            if (previous != null) previous.Dispose();
        }
        protected override void OnDestroy()
        {
            CloseMatch();
            base.OnDestroy();
        }
    }
}
