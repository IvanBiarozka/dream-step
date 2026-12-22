using UnityEngine;
using DreamDuelArena.Gameplay.Player;
using DreamDuelArena.Presentation;
using NUnit.Framework;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>A remote drawn from server snapshots: delay, smoothness, gaps, teleports, sim untouched.</summary>
    public sealed class SnapshotInterpolationTests
    {
        private const float TicksPerSecond = 60f;
        private const float Frame = 1f / TicksPerSecond;
        private const float Delay = 3f;
        private const float MaxExtrapolation = 2f;
        private const float Step = 0.1f; // metres per tick along x
        private const float Tolerance = 1e-3f;

        private SnapshotInterpolation buffer;

        [SetUp]
        public void SetUp()
        {
            buffer = new SnapshotInterpolation(Delay, MaxExtrapolation);
        }

        [Test]
        public void TheRemoteIsDrawnTheDelayBehindTheNewestSnapshot()
        {
            AddRun(0, 10);

            buffer.TrySample(Frame, TicksPerSecond, out Vector3 position, out float _);

            Assert.That(buffer.RenderTick, Is.EqualTo(10 - Delay).Within(Tolerance));
            Assert.That(position.x, Is.EqualTo((10 - Delay) * Step).Within(Tolerance));
        }

        [Test]
        public void BetweenTwoSnapshotsThePositionIsBlended()
        {
            AddRun(0, 10);
            buffer.TrySample(Frame, TicksPerSecond, out Vector3 _, out float _);

            buffer.TrySample(Frame * 0.5f, TicksPerSecond, out Vector3 halfway, out float _);

            Assert.That(halfway.x, Is.EqualTo((float)buffer.RenderTick * Step).Within(Tolerance));
            Assert.That(buffer.RenderTick % 1d, Is.Not.EqualTo(0d).Within(1e-6));
        }

        [Test]
        public void SteadySnapshotsGiveSteadyMotion()
        {
            AddRun(0, 10);
            buffer.TrySample(Frame, TicksPerSecond, out Vector3 previous, out float _);
            float largestStep = 0f;
            float smallestStep = float.MaxValue;

            for (uint tick = 11; tick < 70; tick++)
            {
                Add(tick);
                buffer.TrySample(Frame, TicksPerSecond, out Vector3 now, out float _);
                float moved = now.x - previous.x;
                largestStep = Mathf.Max(largestStep, moved);
                smallestStep = Mathf.Min(smallestStep, moved);
                previous = now;
            }

            Assert.That(smallestStep, Is.GreaterThan(Step * 0.9f));
            Assert.That(largestStep, Is.LessThan(Step * 1.1f));
        }

        [Test]
        public void WhenSnapshotsStopTheRemoteGoesOnBrieflyThenHolds()
        {
            AddRun(0, 10);
            buffer.TrySample(Frame, TicksPerSecond, out Vector3 _, out float _);

            Vector3 position = Vector3.zero;

            for (int frame = 0; frame < 30; frame++)
                buffer.TrySample(Frame, TicksPerSecond, out position, out float _);

            Assert.That(buffer.RenderTick, Is.EqualTo(10 + MaxExtrapolation).Within(Tolerance));
            Assert.That(position.x, Is.EqualTo((10 + MaxExtrapolation) * Step).Within(Tolerance));
        }

        [Test]
        public void ALostSnapshotIsBridged()
        {
            AddRun(0, 5);
            Add(7);
            AddRun(8, 12);
            buffer.TrySample(Frame, TicksPerSecond, out Vector3 _, out float _);

            for (int frame = 0; frame < 3; frame++)
                buffer.TrySample(Frame * 0.5f, TicksPerSecond, out Vector3 _, out float _);

            buffer.TrySample(Frame, TicksPerSecond, out Vector3 position, out float _);

            Assert.That(position.x, Is.EqualTo((float)buffer.RenderTick * Step).Within(Tolerance));
        }

        [Test]
        public void ATeleportIsNotSmearedAcrossTheMap()
        {
            AddRun(0, 5);
            AddAt(6, 20f);
            AddAt(7, 20f);
            AddAt(8, 20f);
            buffer.TrySample(Frame, TicksPerSecond, out Vector3 before, out float _);
            AddAt(9, 20f);
            AddAt(10, 20f);

            buffer.TrySample(Frame, TicksPerSecond, out Vector3 after, out float _);

            Assert.That(before.x, Is.EqualTo(5 * Step).Within(Tolerance));
            Assert.That(after.x, Is.EqualTo(20f));
        }

        [Test]
        public void OldOrRepeatedSnapshotsDoNotGoBackInTime()
        {
            AddRun(0, 10);

            Add(4);
            buffer.Add(new RemoteSnapshot(10, new Vector3(5f, 0f, 0f), 0f));

            Assert.That(buffer.Count, Is.EqualTo(11));
            buffer.TrySample(Frame, TicksPerSecond, out Vector3 _, out float _);
            Assert.That(buffer.RenderTick, Is.EqualTo(10 - Delay).Within(Tolerance));
        }

        [Test]
        public void YawTurnsTheShortWayRound()
        {
            buffer.Add(new RemoteSnapshot(0, Vector3.zero, 350f));
            buffer.Add(new RemoteSnapshot(2, Vector3.zero, 10f));
            buffer.Add(new RemoteSnapshot(4, Vector3.zero, 10f));

            buffer.TrySample(Frame, TicksPerSecond, out Vector3 _, out float yaw);

            Assert.That(Mathf.DeltaAngle(yaw, 0f), Is.EqualTo(0f).Within(0.5f));
        }

        [Test]
        public void DrawingTheBodyLeavesTheSimulationAlone()
        {
            GameObject player = new GameObject("Remote");
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            visual.transform.localPosition = new Vector3(0f, 1f, 0f);
            PlayerMoveComponent move = player.AddComponent<PlayerMoveComponent>();
            move.Initialize(new Vector3(1f, 0f, 2f), 0f);
            PlayerSnapshot before = move.Capture();

            RemoteVisualSystem.Apply(visual.transform, new Vector3(0f, 1f, 0f), new Vector3(5f, 0f, 5f), 90f);

            Assert.That(move.Capture().Move.Position, Is.EqualTo(before.Move.Position));
            Assert.That(player.transform.position, Is.EqualTo(new Vector3(1f, 0f, 2f)));
            Assert.That(visual.transform.position, Is.EqualTo(new Vector3(5f, 1f, 5f)));
            Object.DestroyImmediate(player);
        }

        private void AddRun(uint from, uint to)
        {
            for (uint tick = from; tick <= to; tick++)
                Add(tick);
        }

        private void AddAt(uint tick, float x) => buffer.Add(new RemoteSnapshot(tick, new Vector3(x, 0f, 0f), 0f));

        private void Add(uint tick) => buffer.Add(new RemoteSnapshot(tick, new Vector3(tick * Step, 0f, 0f), 0f));
    }
}
