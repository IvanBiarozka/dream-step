using DreamDuelArena.Loop;
using UnityEngine;

namespace DreamDuelArena.Bootstrap
{
    public sealed class UnityFrameClock : IFrameClock
    {
        public float DeltaTime => Time.unscaledDeltaTime;
    }
}
