using UnityEngine;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Client: which server tick the opponent is drawn at right now. The local player sends it with its input,
    /// so the server can judge a swing against what this player saw (the sword's lag policy).
    /// </summary>
    public sealed class OpponentViewComponent : MonoBehaviour
    {
        private RemoteInterpolationComponent opponent;

        /// <summary>The drawn server tick, fractional; 0 while no opponent is drawn.</summary>
        public double ViewTick => opponent != null && opponent.IsActive ? opponent.RenderTick : 0d;

        public void Watch(RemoteInterpolationComponent remote) => opponent = remote;
    }
}
