using System;
using UnityEngine;
using DreamDuelArena.Application;
using DreamDuelArena.Infrastructure.Content;
using DreamDuelArena.Loop;
using VContainer;
using VContainer.Unity;

namespace DreamDuelArena.Bootstrap
{
    [DisallowMultipleComponent]
    public sealed class AppLifetimeScope : LifetimeScope
    {
        private const string ServerArgument = "--server";

        private static AppLifetimeScope active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetGuard()
        {
            active = null;
        }

        protected override void Awake()
        {
            if (active != null && active != this)
            {
                Destroy(gameObject);
                return;
            }

            active = this;
            DontDestroyOnLoad(gameObject);

            try
            {
                base.Awake();
            }
            catch
            {
                active = null;
                throw;
            }
        }

        protected override void Configure(IContainerBuilder builder)
        {
            RuntimeMode mode = ResolveRuntimeMode();

            builder.RegisterInstance(mode);
            builder.Register<AppLoop>(Lifetime.Singleton);
            builder.Register<UnityFrameClock>(Lifetime.Singleton).As<IFrameClock>();
            builder.Register<UnityAppStartup>(Lifetime.Singleton).As<IAppStartup>();
            builder.Register<SessionScopeHost>(Lifetime.Singleton);
            builder.RegisterEntryPoint<AppEntryPoint>().AsSelf();
        }

        protected override void OnDestroy()
        {
            if (active == this)
                active = null;

            base.OnDestroy();
        }

        private static RuntimeMode ResolveRuntimeMode()
        {
#if UNITY_SERVER
            return RuntimeMode.Server;
#else
            bool isServer = Array.IndexOf(Environment.GetCommandLineArgs(), ServerArgument) >= 0;
            return isServer ? RuntimeMode.Server : RuntimeMode.Client;
#endif
        }
    }
}
