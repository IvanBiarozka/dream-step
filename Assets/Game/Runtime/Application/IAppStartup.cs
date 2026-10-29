using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace DreamDuelArena.Application
{
    public interface IAppStartup
    {
        UniTask<IDisposable> StartAsync(RuntimeMode mode, CancellationToken cancellation);
    }
}
