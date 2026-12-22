using System;
using System.Collections;
using System.Threading;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Cysharp.Threading.Tasks;
using DreamDuelArena.Gameplay.Maps;
using DreamDuelArena.Infrastructure.Content;
using NUnit.Framework;

namespace DreamDuelArena.Tests
{
    /// <summary>Map scenes from Addressables: lease, cancel midway, failure and retry, repeated reloads.</summary>
    public sealed class ContentLifecycleTests
    {
        private const string MapScene = "MapCanyons";
        private const string MissingScene = "NoSuchMap";
        private const int MaxWaitFrames = 120;
        private const int Cycles = 10;
        private const long AllowedGrowthBytes = 8L * 1024 * 1024;

        private readonly ContentLoader loader = new ContentLoader();

        [UnityTest]
        public IEnumerator ALeasedMapIsLoadedUntilTheLeaseIsDisposed() =>
            UniTask.ToCoroutine(async () =>
            {
                MapLease lease = await loader.LoadMapAsync(MapScene, CancellationToken.None);
                bool hasMap = FindMap(lease.Scene) != null;

                lease.Dispose();
                await WaitForUnload();

                Assert.That(hasMap, Is.True);
                Assert.That(IsLoaded(), Is.False);
            });

        [UnityTest]
        public IEnumerator ALoadCancelledMidwayReleasesTheLateScene() =>
            UniTask.ToCoroutine(async () =>
            {
                using CancellationTokenSource cancel = new CancellationTokenSource();
                UniTask<MapLease> load = loader.LoadMapAsync(MapScene, cancel.Token);
                cancel.Cancel();
                bool isCancelled = false;

                try
                {
                    await load;
                }
                catch (OperationCanceledException)
                {
                    isCancelled = true;
                }

                await WaitForUnload();

                Assert.That(isCancelled, Is.True);
                Assert.That(IsLoaded(), Is.False);
            });

        [UnityTest]
        public IEnumerator AFailedLoadLeavesNothingBehindAndARetryWorks() =>
            UniTask.ToCoroutine(async () =>
            {
                LogAssert.ignoreFailingMessages = true;
                bool isFailed = false;

                try
                {
                    await loader.LoadMapAsync(MissingScene, CancellationToken.None);
                }
                catch (InvalidOperationException)
                {
                    isFailed = true;
                }

                LogAssert.ignoreFailingMessages = false;
                MapLease retry = await loader.LoadMapAsync(MapScene, CancellationToken.None);
                uint first = FindMap(retry.Scene).CollisionHash();
                retry.Dispose();
                await WaitForUnload();
                MapLease again = await loader.LoadMapAsync(MapScene, CancellationToken.None);
                uint second = FindMap(again.Scene).CollisionHash();
                again.Dispose();
                await WaitForUnload();

                Assert.That(isFailed, Is.True);
                Assert.That(second, Is.EqualTo(first));
            });

        [UnityTest]
        public IEnumerator LoadingAndUnloadingAgainAndAgainDoesNotGrow() =>
            UniTask.ToCoroutine(async () =>
            {
                await Cycle();
                await Resources.UnloadUnusedAssets();
                long before = Profiler.GetTotalAllocatedMemoryLong();
                int scenesBefore = SceneManager.sceneCount;

                for (int i = 0; i < Cycles; i++)
                    await Cycle();

                await Resources.UnloadUnusedAssets();
                long growth = Profiler.GetTotalAllocatedMemoryLong() - before;

                Assert.That(SceneManager.sceneCount, Is.EqualTo(scenesBefore));
                Assert.That(growth, Is.LessThan(AllowedGrowthBytes), $"grew by {growth} bytes over {Cycles} cycles");
            });

        private async UniTask Cycle()
        {
            MapLease lease = await loader.LoadMapAsync(MapScene, CancellationToken.None);
            lease.Dispose();
            await WaitForUnload();
        }

        private static bool IsLoaded() => SceneManager.GetSceneByName(MapScene).isLoaded;

        private static async UniTask WaitForUnload()
        {
            for (int i = 0; i < MaxWaitFrames && IsLoaded(); i++)
                await UniTask.Yield();
        }

        private static MapComponent FindMap(Scene scene)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                MapComponent map = root.GetComponentInChildren<MapComponent>();

                if (map != null)
                    return map;
            }

            return null;
        }
    }
}
