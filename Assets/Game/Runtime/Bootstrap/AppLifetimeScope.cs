using System;
using DreamDuelArena.Application;
using DreamDuelArena.Infrastructure.Content;
using DreamDuelArena.Loop;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace DreamDuelArena.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class AppLifetimeScope : LifetimeScope
    {
        private static AppLifetimeScope active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGuard() { active = null; }

        protected override void Awake()
        {
            if (active != null && active != this)
            {
                Destroy(gameObject);
                return;
            }
            active = this;
            DontDestroyOnLoad(gameObject);
            try { base.Awake(); }
            catch { active = null; throw; }
        }

        protected override void Configure(IContainerBuilder builder)
        {
#if UNITY_SERVER
            var mode = RuntimeMode.Server;
#else
            var mode = Array.IndexOf(Environment.GetCommandLineArgs(), "--server") >= 0
                ? RuntimeMode.Server : RuntimeMode.Client;
#endif
            builder.RegisterInstance(mode);
            builder.RegisterInstance(this);
            builder.Register<AppLoop>(Lifetime.Singleton);
            builder.Register<UnityFrameClock>(Lifetime.Singleton).As<IFrameClock>();
            builder.Register<UnityAppStartup>(Lifetime.Singleton).As<IAppStartup>();
            builder.Register<SessionScopeHost>(Lifetime.Singleton);
            builder.RegisterEntryPoint<AppEntryPoint>().AsSelf();
        }

        protected override void OnDestroy()
        {
            if (active == this) active = null;
            base.OnDestroy();
        }
    }
}
