using System;
using System.Threading;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using Cysharp.Threading.Tasks;

namespace DreamDuelArena.Infrastructure.Content
{
    /// <summary>
    /// Loads a map scene from Addressables outside the network (training, tools, tests) and hands out a lease.
    /// A load cannot be stopped half way, so a cancelled one is waited for and its scene released at once; a
    /// failed one releases its handle before the error goes up, so a retry starts clean.
    /// </summary>
    public sealed class ContentLoader
    {
        public async UniTask<MapLease> LoadMapAsync(string sceneAddress, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            AsyncOperationHandle<SceneInstance> handle =
                Addressables.LoadSceneAsync(sceneAddress, LoadSceneMode.Additive);
            await handle.Task;

            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Exception failure = handle.OperationException;
                Addressables.Release(handle);
                throw new InvalidOperationException($"Map scene {sceneAddress} failed to load.", failure);
            }

            if (cancellation.IsCancellationRequested)
            {
                await Addressables.UnloadSceneAsync(handle).Task;
                throw new OperationCanceledException(cancellation);
            }

            return new MapLease(handle);
        }
    }
}
