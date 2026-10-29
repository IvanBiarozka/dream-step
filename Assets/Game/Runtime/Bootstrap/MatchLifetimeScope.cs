using DreamDuelArena.Application;
using DreamDuelArena.Loop;
using VContainer;
using VContainer.Unity;

namespace DreamDuelArena.Bootstrap
{
    public sealed class MatchLifetimeScope : LifetimeScope
    {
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
    }
}
