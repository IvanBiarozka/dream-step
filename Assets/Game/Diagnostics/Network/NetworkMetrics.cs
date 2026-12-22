using System;

namespace DreamDuelArena.Diagnostics
{
    /// <summary>
    /// Collects the client's network numbers without allocating: RTT and jitter (smoothed as in RFC 3550), loss
    /// from gaps between reconcile ticks, prediction corrections, reconciles per second, ticks per frame and the
    /// input round trip in ticks. The
    /// counters live in one-second buckets; a snapshot sums the last WindowSeconds of them.
    /// </summary>
    public sealed class NetworkMetrics
    {
        public const int WindowSeconds = 5;
        public const float CorrectionEpsilon = 0.01f;

        private const double RttGain = 1d / 8d;
        private const double JitterGain = 1d / 16d;
        private const float CentimetresPerMetre = 100f;

        private readonly Bucket[] buckets = new Bucket[WindowSeconds];
        private double rttMs;
        private double jitterMs;
        private double lastRttSample;
        private bool hasRtt;
        private uint lastReconcileTick;
        private bool hasReconcile;
        private int inputRoundTripTicks;

        public void RecordRtt(double sampleMs)
        {
            if (!hasRtt)
            {
                rttMs = sampleMs;
                lastRttSample = sampleMs;
                hasRtt = true;
                return;
            }

            jitterMs += (Math.Abs(sampleMs - lastRttSample) - jitterMs) * JitterGain;
            rttMs += (sampleMs - rttMs) * RttGain;
            lastRttSample = sampleMs;
        }

        /// <summary>A reconcile for a tick; skipped ticks count as lost, older or repeated ticks are ignored.</summary>
        public void RecordReconcile(uint tick, double nowSeconds)
        {
            if (hasReconcile && tick <= lastReconcileTick)
                return;

            ref Bucket bucket = ref Current(nowSeconds);

            if (hasReconcile)
                bucket.Missing += (int)(tick - lastReconcileTick - 1);

            bucket.Received++;
            lastReconcileTick = tick;
            hasReconcile = true;
        }

        /// <summary>How far the server moved the predicted player at a reconcile, in metres.</summary>
        public void RecordCorrection(float metres, double nowSeconds)
        {
            ref Bucket bucket = ref Current(nowSeconds);
            bucket.CorrectionSum += metres;
            bucket.Corrections++;

            if (metres > bucket.CorrectionMax)
                bucket.CorrectionMax = metres;

            if (metres > CorrectionEpsilon)
                bucket.OverEpsilon++;
        }

        /// <summary>Ticks run in one frame: more than one means the client was catching up.</summary>
        public void RecordFrameTicks(int ticks, double nowSeconds)
        {
            ref Bucket bucket = ref Current(nowSeconds);

            if (ticks > bucket.MaxTicksPerFrame)
                bucket.MaxTicksPerFrame = ticks;
        }

        /// <summary>Ticks from sending an input until the server's answer to it came back.</summary>
        public void RecordInputRoundTrip(int ticks) => inputRoundTripTicks = ticks;

        public NetworkMetricsSnapshot Snapshot(double nowSeconds)
        {
            long now = SecondOf(nowSeconds);
            Bucket total = default;
            int seconds = 0;

            for (int i = 0; i < buckets.Length; i++)
            {
                Bucket bucket = buckets[i];

                if (!bucket.IsUsed || now - bucket.Second >= WindowSeconds || bucket.Second > now)
                    continue;

                seconds++;
                total.Received += bucket.Received;
                total.Missing += bucket.Missing;
                total.CorrectionSum += bucket.CorrectionSum;
                total.Corrections += bucket.Corrections;
                total.OverEpsilon += bucket.OverEpsilon;
                total.CorrectionMax = Math.Max(total.CorrectionMax, bucket.CorrectionMax);
                total.MaxTicksPerFrame = Math.Max(total.MaxTicksPerFrame, bucket.MaxTicksPerFrame);
            }

            int expected = total.Received + total.Missing;
            float loss = expected > 0 ? 100f * total.Missing / expected : 0f;
            float perSecond = seconds > 0 ? (float)total.Received / seconds : 0f;
            float mean = total.Corrections > 0 ? (float)(total.CorrectionSum / total.Corrections) : 0f;

            return new NetworkMetricsSnapshot(
                (float)rttMs,
                (float)jitterMs,
                loss,
                perSecond,
                mean * CentimetresPerMetre,
                total.CorrectionMax * CentimetresPerMetre,
                total.OverEpsilon,
                total.MaxTicksPerFrame,
                inputRoundTripTicks);
        }

        private static long SecondOf(double nowSeconds) => (long)Math.Floor(nowSeconds);

        private ref Bucket Current(double nowSeconds)
        {
            long second = SecondOf(nowSeconds);
            ref Bucket bucket = ref buckets[(int)(((second % WindowSeconds) + WindowSeconds) % WindowSeconds)];

            if (!bucket.IsUsed || bucket.Second != second)
                bucket = new Bucket { IsUsed = true, Second = second };

            return ref bucket;
        }

        private struct Bucket
        {
            public bool IsUsed;
            public long Second;
            public int Received;
            public int Missing;
            public double CorrectionSum;
            public int Corrections;
            public int OverEpsilon;
            public float CorrectionMax;
            public int MaxTicksPerFrame;
        }
    }
}
