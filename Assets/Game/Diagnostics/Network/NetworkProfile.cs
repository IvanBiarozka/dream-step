using System;

namespace DreamDuelArena.Diagnostics
{
    /// <summary>
    /// A bad-network condition for tests: round trip, jitter, loss and loss bursts. Applied to every process of a
    /// run (Fish-Net delays only outgoing packets), so each direction gets half the RTT.
    /// </summary>
    [Serializable]
    public sealed class NetworkProfile
    {
        public string Name = "custom";
        public int RttMs;
        public int JitterMs;
        public float LossPercent;

        // Every BurstPeriodSeconds the link drops everything for BurstSeconds; 0 turns bursts off.
        public float BurstPeriodSeconds;
        public float BurstSeconds;

        public int OneWayMs => RttMs / 2;

        public bool IsClean => RttMs <= 0 && JitterMs <= 0 && LossPercent <= 0f && !HasBursts;

        public bool HasBursts => BurstPeriodSeconds > 0f && BurstSeconds > 0f;

        /// <summary>Packet loss (0..1) for packets sent at this moment of the run.</summary>
        public double LossAt(double secondsSinceStart)
        {
            if (HasBursts && secondsSinceStart % BurstPeriodSeconds < BurstSeconds)
                return 1d;

            return LossPercent / 100d;
        }

        /// <summary>One-way delay for packets sent now; random01 is uniform in [0, 1).</summary>
        public long LatencyAt(double random01) => OneWayMs + (long)Math.Round(random01 * JitterMs);
    }
}
