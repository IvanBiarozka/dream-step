using DreamDuelArena.Application;
using DreamDuelArena.Gameplay.Player;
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
            builder.Register<PlayerRegistry>(Lifetime.Scoped);
            builder.Register<PlayerEntityFactory>(Lifetime.Scoped);
            builder.Register<InputCollectSystem>(Lifetime.Scoped);
            builder.RegisterBuildCallback(OnContainerBuilt);
        }

        private static void OnContainerBuilt(IObjectResolver container)
        {
            container.Resolve<ScopeLifetime>();
            FrameSystemGroup frame = container.Resolve<FrameSystemGroup>();
            container.Resolve<PlayerEntityFactory>();
            frame.Add(container.Resolve<InputCollectSystem>());
        }
    }
}
