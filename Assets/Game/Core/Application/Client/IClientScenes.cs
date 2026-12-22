using System.Threading;
using Cysharp.Threading.Tasks;

namespace DreamDuelArena.Application
{
    /// <summary>Loads the menu and the arena; at most one of them is loaded at a time.</summary>
    public interface IClientScenes
    {
        UniTask<IMenuView> LoadMenuAsync(CancellationToken cancellation);

        UniTask UnloadMenuAsync();

        UniTask<IMatchSession> LoadArenaAsync(CancellationToken cancellation);

        UniTask UnloadArenaAsync();

        void Quit();
    }
}
