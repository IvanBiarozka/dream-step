using System;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace DreamDuelArena.Infrastructure.Content
{
    /// <summary>Owns one loaded map scene; disposing unloads it and releases its Addressables handle, once.</summary>
    public sealed class MapLease : IDisposable
    {
        private AsyncOperationHandle<SceneInstance> handle;

        public Scene Scene { get; }

        public MapLease(AsyncOperationHandle<SceneInstance> handle)
        {
            this.handle = handle;
            Scene = handle.Result.Scene;
        }

        public void Dispose()
        {
            if (!handle.IsValid())
                return;

            Addressables.UnloadSceneAsync(handle);
            handle = default;
        }
    }
}
