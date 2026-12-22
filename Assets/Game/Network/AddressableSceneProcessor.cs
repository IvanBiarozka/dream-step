using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using FishNet.Managing.Scened;

namespace DreamDuelArena.Network
{
    using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

    /// <summary>
    /// The one adapter between Addressables and Fish-Net's scene lifecycle: when the network loads a map scene
    /// (by its name, which is also its Addressables address), the scene comes from Addressables. Every handle has
    /// one owner, this processor; whatever it still holds is released when it is destroyed with the arena.
    /// </summary>
    public sealed class AddressableSceneProcessor : SceneProcessorBase
    {
        private readonly List<AsyncOperationHandle<SceneInstance>> owned =
            new List<AsyncOperationHandle<SceneInstance>>();

        private readonly List<AsyncOperationHandle<SceneInstance>> loading =
            new List<AsyncOperationHandle<SceneInstance>>();

        private readonly List<AsyncOperation> activations = new List<AsyncOperation>();
        private readonly List<Scene> scenes = new List<Scene>();
        private AsyncOperationHandle<SceneInstance> current;
        private AsyncOperation currentUnload;
        private AsyncOperationHandle<SceneInstance> currentAddressableUnload;

        private void OnDestroy()
        {
            int released = 0;

            foreach (AsyncOperationHandle<SceneInstance> handle in owned)
            {
                if (!handle.IsValid())
                    continue;

                Addressables.UnloadSceneAsync(handle);
                released++;
            }

            owned.Clear();

            if (released > 0)
                Debug.Log($"[Map] released {released} map scene(s) with the arena");
        }

        public override void LoadStart(LoadQueueData queueData)
        {
            base.LoadStart(queueData);
            loading.Clear();
            activations.Clear();
            current = default;
        }

        public override void LoadEnd(LoadQueueData queueData)
        {
            base.LoadEnd(queueData);
            loading.Clear();
            activations.Clear();
            current = default;
        }

        public override void UnloadStart(UnloadQueueData queueData)
        {
            base.UnloadStart(queueData);
            scenes.Clear();
        }

        public override void BeginLoadAsync(string sceneName, LoadSceneParameters parameters)
        {
            Debug.Log($"[Map] loading scene {sceneName} from Addressables");
            current = Addressables.LoadSceneAsync(
                sceneName,
                parameters,
                SceneReleaseMode.ReleaseSceneWhenSceneUnloaded,
                false);
            loading.Add(current);
            owned.Add(current);
        }

        public override void BeginUnloadAsync(Scene scene)
        {
            currentUnload = null;
            currentAddressableUnload = default;
            int index = OwnedIndex(scene);

            if (index < 0)
            {
                currentUnload = UnitySceneManager.UnloadSceneAsync(scene);
                return;
            }

            currentAddressableUnload = Addressables.UnloadSceneAsync(owned[index]);
            owned.RemoveAt(index);
        }

        public override bool IsPercentComplete()
        {
            if (current.IsValid())
                return current.IsDone;

            if (currentAddressableUnload.IsValid())
                return currentAddressableUnload.IsDone;

            return currentUnload == null || currentUnload.isDone;
        }

        public override float GetPercentComplete()
        {
            if (current.IsValid())
                return current.PercentComplete;

            if (currentAddressableUnload.IsValid())
                return currentAddressableUnload.PercentComplete;

            return currentUnload == null ? 1f : currentUnload.progress;
        }

        public override Scene GetLastLoadedScene()
        {
            if (!current.IsValid() || current.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError("[Map] a map scene failed to load from Addressables");
                return default;
            }

            return current.Result.Scene;
        }

        public override void AddLoadedScene(Scene scene)
        {
            base.AddLoadedScene(scene);
            scenes.Add(scene);
        }

        public override List<Scene> GetLoadedScenes() => scenes;

        public override void ActivateLoadedScenes()
        {
            foreach (AsyncOperationHandle<SceneInstance> handle in loading)
            {
                if (handle.IsValid() && handle.Status == AsyncOperationStatus.Succeeded)
                    activations.Add(handle.Result.ActivateAsync());
            }
        }

        public override IEnumerator AsyncsIsDone()
        {
            while (!AreActivationsDone())
                yield return null;
        }

        private bool AreActivationsDone()
        {
            foreach (AsyncOperation activation in activations)
            {
                if (!activation.isDone)
                    return false;
            }

            return true;
        }

        private int OwnedIndex(Scene scene)
        {
            for (int i = 0; i < owned.Count; i++)
            {
                if (owned[i].IsValid() && owned[i].IsDone && owned[i].Result.Scene == scene)
                    return i;
            }

            return -1;
        }
    }
}
