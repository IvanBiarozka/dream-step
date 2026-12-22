using System;
using UnityEngine;
using DreamDuelArena.Diagnostics;
using DreamDuelArena.Editor;
using NUnit.Framework;
using Object = UnityEngine.Object;

namespace DreamDuelArena.Tests.EditMode
{
    /// <summary>Network metrics, bad-network profiles and the overlay (T07b).</summary>
    public sealed class NetworkMetricsTests
    {
        private NetworkMetrics metrics;

        [SetUp]
        public void SetUp()
        {
            metrics = new NetworkMetrics();
        }

        [Test]
        public void AlternatingRoundTripsGiveTheirSpreadAsJitter()
        {
            for (int i = 0; i < 400; i++)
                metrics.RecordRtt(i % 2 == 0 ? 100d : 120d);

            NetworkMetricsSnapshot snapshot = metrics.Snapshot(0d);

            Assert.That(snapshot.JitterMs, Is.EqualTo(20f).Within(0.5f));
            Assert.That(snapshot.RttMs, Is.EqualTo(110f).Within(2f));
        }

        [Test]
        public void SkippedReconcileTicksCountAsLoss()
        {
            for (uint tick = 1; tick <= 100; tick++)
            {
                if (tick % 10 != 0)
                    metrics.RecordReconcile(tick, 0.5d);
            }

            metrics.RecordReconcile(50, 0.5d);

            NetworkMetricsSnapshot snapshot = metrics.Snapshot(0.5d);
            Assert.That(snapshot.LossPercent, Is.EqualTo(100f * 9 / 99).Within(0.01f));
            Assert.That(snapshot.ReconcilesPerSecond, Is.EqualTo(90f));
        }

        [Test]
        public void CorrectionsReportMeanMaximumAndHowManyWereVisible()
        {
            metrics.RecordCorrection(0f, 1d);
            metrics.RecordCorrection(0.004f, 1d);
            metrics.RecordCorrection(0.2f, 1d);

            NetworkMetricsSnapshot snapshot = metrics.Snapshot(1d);

            Assert.That(snapshot.CorrectionMeanCm, Is.EqualTo(6.8f).Within(0.01f));
            Assert.That(snapshot.CorrectionMaxCm, Is.EqualTo(20f).Within(0.01f));
            Assert.That(snapshot.CorrectionsOverEpsilon, Is.EqualTo(1));
        }

        [Test]
        public void OldSecondsLeaveTheWindow()
        {
            metrics.RecordCorrection(0.5f, 1d);
            metrics.RecordFrameTicks(4, 1d);

            NetworkMetricsSnapshot later = metrics.Snapshot(1d + NetworkMetrics.WindowSeconds);

            Assert.That(later.CorrectionMaxCm, Is.Zero);
            Assert.That(later.MaxTicksPerFrame, Is.Zero);
        }

        [Test]
        public void RecordingDoesNotAllocate()
        {
            Record(10);
            long before = GC.GetAllocatedBytesForCurrentThread();

            Record(1000);

            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
        }

        [Test]
        public void BurstsDropEverythingForTheirShareOfThePeriod()
        {
            NetworkProfile profile = new NetworkProfile
            {
                RttMs = 100,
                LossPercent = 1f,
                BurstPeriodSeconds = 5f,
                BurstSeconds = 0.3f,
            };

            Assert.That(profile.LossAt(0.1d), Is.EqualTo(1d));
            Assert.That(profile.LossAt(1d), Is.EqualTo(0.01d).Within(1e-9));
            Assert.That(profile.LossAt(5.2d), Is.EqualTo(1d));
            Assert.That(profile.IsClean, Is.False);
        }

        [Test]
        public void JitterAddsUpToItsSizeToHalfTheRoundTrip()
        {
            NetworkProfile profile = new NetworkProfile { RttMs = 100, JitterMs = 30 };

            Assert.That(profile.LatencyAt(0d), Is.EqualTo(50));
            Assert.That(profile.LatencyAt(0.999d), Is.EqualTo(80));
            Assert.That(new NetworkProfile().IsClean, Is.True);
        }

        [Test]
        public void TheProfileSetHoldsTheWholeMatrixAndTheBaselineNames()
        {
            NetworkProfileSet set = NetworkProfileTools.LoadOrCreate();

            Assert.That(set.TryFind("rtt100-jitter30", out NetworkProfile named), Is.True);
            Assert.That(named.JitterMs, Is.EqualTo(30));
            Assert.That(set.TryFind("rtt150-j30-l3", out NetworkProfile corner), Is.True);
            Assert.That(corner.LossPercent, Is.EqualTo(3f));
            Assert.That(set.TryFind("rtt100-burst", out NetworkProfile burst), Is.True);
            Assert.That(burst.HasBursts, Is.True);
        }

        [Test]
        public void TheOverlayTogglesAndShowsTheNumbers()
        {
            NetworkOverlayComponent overlay = HudTools.CreateNetworkOverlay();
            NetworkMetricsSnapshot snapshot = new NetworkMetricsSnapshot(105f, 4f, 1.5f, 60f, 0.3f, 12f, 2, 1, 3);

            overlay.Toggle();
            overlay.Show(snapshot, "rtt100");

            Assert.That(overlay.IsShown, Is.True);
            Assert.That(overlay.DisplayedText, Does.Contain("RTT 105"));
            Assert.That(overlay.DisplayedText, Does.Contain("rtt100"));
            Object.DestroyImmediate(overlay.transform.root.gameObject);
        }

        private void Record(int times)
        {
            for (int i = 0; i < times; i++)
            {
                double now = i * 0.01d;
                metrics.RecordRtt(100d + i % 7);
                metrics.RecordReconcile((uint)(i + 1), now);
                metrics.RecordCorrection(0.001f * (i % 5), now);
                metrics.RecordFrameTicks(1 + i % 2, now);
                metrics.RecordInputRoundTrip(3);
            }
        }
    }
}
