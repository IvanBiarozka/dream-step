using UnityEngine;

namespace DreamDuelArena.Presentation
{
    /// <summary>Where the server had a remote player at one of its ticks; the opponent is drawn from these.</summary>
    public readonly struct RemoteSnapshot
    {
        public readonly uint Tick;
        public readonly Vector3 Position;
        public readonly float Yaw;

        public RemoteSnapshot(uint tick, Vector3 position, float yaw)
        {
            Tick = tick;
            Position = position;
            Yaw = yaw;
        }
    }
}
