using System;
using UnityEngine;

namespace DreamDuelArena.Presentation
{
    /// <summary>
    /// Draws a remote player a few ticks in the past, between two server snapshots, so it moves smoothly instead
    /// of jumping with every correction. The playback clock runs at the tick rate and is pulled gently towards
    /// "newest minus delay"; when snapshots stop it extrapolates a little, then holds. Presentation only.
    /// </summary>
    public sealed class SnapshotInterpolation
    {
        public const int Capacity = 32;

        // Far from the target (a long stall, a rejoin): jump the clock instead of drifting for seconds.
        private const float SnapTicks = 12f;

        // Share of the clock error corrected per second; small, so jitter does not shake the speed.
        private const float CatchUpPerSecond = 2f;

        // Metres per tick no motion reaches (a dash is about 0.4): further apart is a teleport (a new round).
        private const float TeleportDistancePerTick = 1f;

        private readonly RemoteSnapshot[] snapshots = new RemoteSnapshot[Capacity];
        private readonly float delayTicks;
        private readonly float maxExtrapolationTicks;
        private int first;
        private int count;
        private double playback;
        private bool hasPlayback;

        public SnapshotInterpolation(float delayTicks, float maxExtrapolationTicks)
        {
            this.delayTicks = delayTicks;
            this.maxExtrapolationTicks = maxExtrapolationTicks;
        }

        public int Count => count;

        private RemoteSnapshot Newest => snapshots[Index(count - 1)];

        /// <summary>The tick being drawn, in the snapshots' tick space; fractional between snapshots.</summary>
        public double RenderTick => playback;

        /// <summary>Keeps snapshots in tick order; an old or repeated tick only replaces an equal one.</summary>
        public void Add(in RemoteSnapshot snapshot)
        {
            if (count > 0 && snapshot.Tick < Newest.Tick)
                return;

            if (count > 0 && snapshot.Tick == Newest.Tick)
            {
                snapshots[Index(count - 1)] = snapshot;
                return;
            }

            if (count == Capacity)
            {
                first = (first + 1) % Capacity;
                count--;
            }

            snapshots[Index(count)] = snapshot;
            count++;
        }

        public void Clear()
        {
            count = 0;
            first = 0;
            hasPlayback = false;
        }

        /// <summary>Moves the playback clock by one frame and returns the pose to draw.</summary>
        public bool TrySample(float deltaSeconds, float ticksPerSecond, out Vector3 position, out float yaw)
        {
            position = default;
            yaw = 0f;

            if (count == 0)
                return false;

            AdvanceClock(deltaSeconds, ticksPerSecond);
            Sample(playback, out position, out yaw);

            return true;
        }

        private RemoteSnapshot At(int i) => snapshots[Index(i)];

        private int Index(int i) => (first + i) % Capacity;

        private void AdvanceClock(float deltaSeconds, float ticksPerSecond)
        {
            double newest = Newest.Tick;
            double target = newest - delayTicks;

            if (!hasPlayback || Math.Abs(target - playback) > SnapTicks)
            {
                playback = target;
                hasPlayback = true;
            }
            else
            {
                playback += deltaSeconds * ticksPerSecond + (target - playback) * CatchUpPerSecond * deltaSeconds;
            }

            playback = Math.Min(playback, newest + maxExtrapolationTicks);
        }

        private void Sample(double tick, out Vector3 position, out float yaw)
        {
            RemoteSnapshot oldest = At(0);

            if (count == 1 || tick <= oldest.Tick)
            {
                position = count == 1 ? Newest.Position : oldest.Position;
                yaw = count == 1 ? Newest.Yaw : oldest.Yaw;
                return;
            }

            if (tick >= Newest.Tick)
            {
                Extrapolate(tick, out position, out yaw);
                return;
            }

            for (int i = count - 2; i >= 0; i--)
            {
                RemoteSnapshot from = At(i);

                if (from.Tick > tick)
                    continue;

                Between(from, At(i + 1), tick, out position, out yaw);
                return;
            }

            position = oldest.Position;
            yaw = oldest.Yaw;
        }

        private static void Between(
            in RemoteSnapshot from,
            in RemoteSnapshot to,
            double tick,
            out Vector3 position,
            out float yaw)
        {
            // A teleport holds the old place until its tick comes, then the next pair starts at the new one.
            if (IsTeleport(from, to))
            {
                position = from.Position;
                yaw = from.Yaw;
                return;
            }

            float t = (float)((tick - from.Tick) / (to.Tick - from.Tick));
            position = Vector3.Lerp(from.Position, to.Position, t);
            yaw = Mathf.LerpAngle(from.Yaw, to.Yaw, t);
        }

        // Past the newest snapshot: keep its velocity for at most maxExtrapolationTicks (the clock is clamped).
        private void Extrapolate(double tick, out Vector3 position, out float yaw)
        {
            RemoteSnapshot newest = Newest;
            RemoteSnapshot previous = At(count - 2);
            yaw = newest.Yaw;

            if (IsTeleport(previous, newest))
            {
                position = newest.Position;
                return;
            }

            Vector3 perTick = (newest.Position - previous.Position) / (newest.Tick - previous.Tick);
            position = newest.Position + perTick * (float)(tick - newest.Tick);
        }

        private static bool IsTeleport(in RemoteSnapshot from, in RemoteSnapshot to)
        {
            float limit = TeleportDistancePerTick * (to.Tick - from.Tick);

            return (to.Position - from.Position).sqrMagnitude > limit * limit;
        }
    }
}
