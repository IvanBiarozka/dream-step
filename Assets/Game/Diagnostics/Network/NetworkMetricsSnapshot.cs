using System.Globalization;

namespace DreamDuelArena.Diagnostics
{
    /// <summary>The client's network health over the last few seconds, read-only for the overlay and logs.</summary>
    public readonly struct NetworkMetricsSnapshot
    {
        public const string CsvHeader =
            "seconds,rtt_ms,jitter_ms,loss_percent,reconciles_per_s,correction_mean_cm,correction_max_cm," +
            "corrections_over_1cm,max_ticks_per_frame,input_round_trip_ticks";

        public readonly float RttMs;
        public readonly float JitterMs;
        public readonly float LossPercent;
        public readonly float ReconcilesPerSecond;
        public readonly float CorrectionMeanCm;
        public readonly float CorrectionMaxCm;
        public readonly int CorrectionsOverEpsilon;
        public readonly int MaxTicksPerFrame;
        public readonly int InputRoundTripTicks;

        public NetworkMetricsSnapshot(
            float rttMs,
            float jitterMs,
            float lossPercent,
            float reconcilesPerSecond,
            float correctionMeanCm,
            float correctionMaxCm,
            int correctionsOverEpsilon,
            int maxTicksPerFrame,
            int inputRoundTripTicks)
        {
            RttMs = rttMs;
            JitterMs = jitterMs;
            LossPercent = lossPercent;
            ReconcilesPerSecond = reconcilesPerSecond;
            CorrectionMeanCm = correctionMeanCm;
            CorrectionMaxCm = correctionMaxCm;
            CorrectionsOverEpsilon = correctionsOverEpsilon;
            MaxTicksPerFrame = maxTicksPerFrame;
            InputRoundTripTicks = inputRoundTripTicks;
        }

        /// <summary>One line for the log; the overlay shows the same numbers in rows.</summary>
        public string ToLogLine() => string.Format(
            CultureInfo.InvariantCulture,
            "rtt={0:F0}ms jitter={1:F1}ms loss={2:F1}% reconciles={3:F0}/s correction mean={4:F2}cm max={5:F1}cm " +
            "over1cm={6} ticksPerFrame={7} inputLoop={8}",
            RttMs,
            JitterMs,
            LossPercent,
            ReconcilesPerSecond,
            CorrectionMeanCm,
            CorrectionMaxCm,
            CorrectionsOverEpsilon,
            MaxTicksPerFrame,
            InputRoundTripTicks);

        public string ToCsvRow(double atSeconds) => string.Format(
            CultureInfo.InvariantCulture,
            "{0:F1},{1:F1},{2:F2},{3:F2},{4:F1},{5:F3},{6:F2},{7},{8},{9}",
            atSeconds,
            RttMs,
            JitterMs,
            LossPercent,
            ReconcilesPerSecond,
            CorrectionMeanCm,
            CorrectionMaxCm,
            CorrectionsOverEpsilon,
            MaxTicksPerFrame,
            InputRoundTripTicks);
    }
}
