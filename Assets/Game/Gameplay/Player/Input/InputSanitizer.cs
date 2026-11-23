using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Brings a frame received from the network into the range a real client can produce. The server never
    /// trusts a client: NaN, huge look deltas and unknown button bits are cut here, before the simulation.
    /// </summary>
    public static class InputSanitizer
    {
        public const float MaxLookCountsPerTick = 2000f;

        private const InputButtons AllButtons = InputButtons.Jump
            | InputButtons.Slide
            | InputButtons.Dash
            | InputButtons.Attack
            | InputButtons.Throw
            | InputButtons.Block;

        public static PlayerInputFrame Sanitize(in PlayerInputFrame frame) => new PlayerInputFrame(
            frame.Tick,
            frame.Epoch,
            frame.Sequence,
            Axis(frame.MoveX),
            Axis(frame.MoveY),
            Look(frame.LookDeltaX),
            Look(frame.LookDeltaY),
            frame.Held & AllButtons,
            frame.Pressed & AllButtons,
            frame.Released & AllButtons);

        private static float Axis(float value) => float.IsFinite(value) ? Mathf.Clamp(value, -1f, 1f) : 0f;

        private static float Look(float value) =>
            float.IsFinite(value) ? Mathf.Clamp(value, -MaxLookCountsPerTick, MaxLookCountsPerTick) : 0f;
    }
}
