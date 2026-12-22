using System;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Match
{
    /// <summary>Round and match rules from the GDD, in seconds; the match system turns them into ticks.</summary>
    [Serializable]
    public sealed class MatchSettings
    {
        [Tooltip("Round wins needed to win the match.")]
        [Min(1)]
        public int RoundsToWin = 3;

        [Tooltip("Frozen countdown before each round: no movement and no attacks.")]
        [Min(0f)]
        public float CountdownSeconds = 3f;

        [Tooltip("Regular time of a round; if both live past it, the capture point opens.")]
        [Min(1f)]
        public float RoundSeconds = 90f;

        [Tooltip("Longest overtime; when it runs out with both alive the round is a draw.")]
        [Min(1f)]
        public float OvertimeSeconds = 60f;

        [Tooltip("Seconds of sole presence on the point needed to win the round.")]
        [Min(0.1f)]
        public float CaptureSeconds = 10f;

        [Tooltip("Pause that shows the round result before the next countdown.")]
        [Min(0f)]
        public float RoundOverSeconds = 3f;
    }
}
