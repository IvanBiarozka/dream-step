using DreamDuelArena.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>Client views of the shurikens: preview, confirmation, rejection, flight and reuse.</summary>
    public sealed class ProjectileViewPoolTests
    {
        private const float Speed = 20f;
        private const float FarAway = 100f;

        private static readonly Vector3 Origin = new Vector3(0f, 1.6f, 0f);

        private GameObject prefab;
        private GameObject parent;
        private ProjectileViewPool pool;

        [SetUp]
        public void SetUp()
        {
            prefab = new GameObject("ShurikenView");
            parent = new GameObject("Views");
            pool = new ProjectileViewPool(prefab, parent.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(parent);
            Object.DestroyImmediate(prefab);
        }

        [Test]
        public void TheServerConfirmationOfAPreviewKeepsOneView()
        {
            pool.ShowPreview(1, 1, Origin, Vector3.forward, Speed, FarAway);

            pool.ShowConfirmed(1, 1, Origin, Vector3.forward, Speed, FarAway, 0f);
            pool.Advance(ProjectileViewPool.PreviewConfirmSeconds + 0.5f);

            Assert.That(pool.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void ShowingTheSameThrowAgainDoesNotDuplicateIt()
        {
            pool.ShowPreview(1, 1, Origin, Vector3.forward, Speed, FarAway);

            pool.ShowPreview(1, 1, Origin, Vector3.forward, Speed, FarAway);

            Assert.That(pool.ActiveCount, Is.EqualTo(1));
        }

        [Test]
        public void APreviewTheServerNeverConfirmsVanishes()
        {
            pool.ShowPreview(1, 1, Origin, Vector3.forward, Speed, FarAway);

            pool.Advance(ProjectileViewPool.PreviewConfirmSeconds + 0.01f);

            Assert.That(pool.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void AViewFliesStraightAtAConstantSpeed()
        {
            pool.ShowConfirmed(2, 1, Origin, Vector3.forward, Speed, FarAway, 0f);

            pool.Advance(0.25f);
            pool.Advance(0.25f);

            Assert.That(pool.TryGetPosition(2, 1, out Vector3 position), Is.True);
            Assert.That(position.z, Is.EqualTo(10f).Within(1e-4f));
            Assert.That(position.y, Is.EqualTo(Origin.y).Within(1e-4f), "no gravity");
        }

        [Test]
        public void ALateShurikenStartsAheadByItsAge()
        {
            pool.ShowConfirmed(2, 1, Origin, Vector3.forward, Speed, FarAway, 0.1f);

            pool.TryGetPosition(2, 1, out Vector3 position);

            Assert.That(position.z, Is.EqualTo(2f).Within(1e-4f));
        }

        [Test]
        public void AViewEndsAtTheFirstWallOnItsLine()
        {
            pool.ShowConfirmed(2, 1, Origin, Vector3.forward, Speed, 3f, 0f);

            pool.Advance(0.1f);
            bool isFlying = pool.ActiveCount == 1;
            pool.Advance(0.1f);

            Assert.That(isFlying, Is.True);
            Assert.That(pool.ActiveCount, Is.EqualTo(0));
        }

        [Test]
        public void AHiddenViewIsReusedForTheNextThrow()
        {
            pool.ShowConfirmed(2, 1, Origin, Vector3.forward, Speed, FarAway, 0f);
            pool.Hide(2, 1);

            pool.ShowConfirmed(2, 2, Origin, Vector3.forward, Speed, FarAway, 0f);

            Assert.That(pool.ActiveCount, Is.EqualTo(1));
            Assert.That(parent.transform.childCount, Is.EqualTo(1));
        }
    }
}
