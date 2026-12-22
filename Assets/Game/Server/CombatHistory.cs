using UnityEngine;
using DreamDuelArena.Gameplay.Combat;

namespace DreamDuelArena.Server
{
    /// <summary>
    /// The last ticks of every player's combat pose on the server, for the sword's lag policy. Bounded: a player
    /// keeps Capacity ticks, and at most MaxPlayers players are tracked. A pose belongs to a round (epoch), and a
    /// query never crosses into another round, so a swing cannot reach a place from before the reset.
    /// </summary>
    public sealed class CombatHistory
    {
        public const int Capacity = 64;
        public const int MaxPlayers = 4;

        private readonly Track[] tracks = new Track[MaxPlayers];

        public CombatHistory()
        {
            for (int i = 0; i < tracks.Length; i++)
                tracks[i] = new Track();
        }

        /// <summary>The pose of a player after the given tick; ticks must grow, a repeated tick replaces.</summary>
        public void Record(int playerId, uint tick, uint epoch, in CombatPose pose)
        {
            Track track = FindOrClaim(playerId);

            if (track != null)
                track.Add(new Entry(tick, epoch, pose));
        }

        public void Forget(int playerId)
        {
            Track track = Find(playerId);

            if (track != null)
                track.Clear();
        }

        /// <summary>
        /// The pose at a possibly fractional tick, blended between the two recorded ticks around it; the block and
        /// crouch come from the earlier one. False when the tick is not kept or belongs to another round.
        /// </summary>
        public bool TryQuery(int playerId, double tick, uint epoch, out CombatPose pose)
        {
            pose = default;
            Track track = Find(playerId);

            if (track == null || track.Count == 0)
                return false;

            return track.TrySample(tick, epoch, out pose);
        }

        private Track Find(int playerId)
        {
            foreach (Track track in tracks)
            {
                if (track.IsUsed && track.PlayerId == playerId)
                    return track;
            }

            return null;
        }

        private Track FindOrClaim(int playerId)
        {
            Track found = Find(playerId);

            if (found != null)
                return found;

            foreach (Track track in tracks)
            {
                if (!track.IsUsed || track.Count == 0)
                {
                    track.Claim(playerId);
                    return track;
                }
            }

            return null;
        }

        private readonly struct Entry
        {
            public readonly uint Tick;
            public readonly uint Epoch;
            public readonly CombatPose Pose;

            public Entry(uint tick, uint epoch, in CombatPose pose)
            {
                Tick = tick;
                Epoch = epoch;
                Pose = pose;
            }
        }

        private sealed class Track
        {
            private readonly Entry[] entries = new Entry[Capacity];
            private int first;

            public bool IsUsed { get; private set; }
            public int PlayerId { get; private set; }
            public int Count { get; private set; }

            private Entry Newest => entries[Index(Count - 1)];

            public void Claim(int playerId)
            {
                IsUsed = true;
                PlayerId = playerId;
                Clear();
            }

            public void Clear()
            {
                first = 0;
                Count = 0;
            }

            public void Add(in Entry entry)
            {
                if (Count > 0 && entry.Tick <= Newest.Tick)
                {
                    if (entry.Tick == Newest.Tick)
                        entries[Index(Count - 1)] = entry;

                    return;
                }

                if (Count == Capacity)
                {
                    first = (first + 1) % Capacity;
                    Count--;
                }

                entries[Index(Count)] = entry;
                Count++;
            }

            public bool TrySample(double tick, uint epoch, out CombatPose pose)
            {
                pose = default;

                if (tick < At(0).Tick || tick > Newest.Tick)
                    return false;

                for (int i = Count - 1; i >= 0; i--)
                {
                    Entry from = At(i);

                    if (from.Tick > tick)
                        continue;

                    Entry to = i + 1 < Count ? At(i + 1) : from;

                    if (from.Epoch != epoch || to.Epoch != epoch)
                        return false;

                    pose = Blend(from, to, tick);
                    return true;
                }

                return false;
            }

            private Entry At(int i) => entries[Index(i)];

            private int Index(int i) => (first + i) % Capacity;

            private static CombatPose Blend(in Entry from, in Entry to, double tick)
            {
                if (to.Tick == from.Tick)
                    return from.Pose;

                float t = (float)((tick - from.Tick) / (to.Tick - from.Tick));
                Vector3 position = Vector3.Lerp(from.Pose.Position, to.Pose.Position, t);
                float yaw = Mathf.LerpAngle(from.Pose.Yaw, to.Pose.Yaw, t);

                return new CombatPose(position, yaw, from.Pose.IsLow, from.Pose.IsBlocking);
            }
        }
    }
}
