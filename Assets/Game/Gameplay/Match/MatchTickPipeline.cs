namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// The one definition of what a simulation tick does to a player: combat actions first, then the motor.
    /// The offline loop, the network adapter (live ticks and replays) and the tests all call it, so no
    /// path can order the systems differently.
    /// </summary>
    public static class MatchTickPipeline
    {
        // Mouse counts to degrees until the settings task (T16) provides a user-set sensitivity.
        public const float LookDegreesPerCount = 0.1f;

        /// <summary>The frame with the look deltas converted from mouse counts to degrees.</summary>
        public static PlayerInputFrame ScaleLook(in PlayerInputFrame frame) => new PlayerInputFrame(
            frame.Tick,
            frame.Epoch,
            frame.Sequence,
            frame.MoveX,
            frame.MoveY,
            frame.LookDeltaX * LookDegreesPerCount,
            frame.LookDeltaY * LookDegreesPerCount,
            frame.Held,
            frame.Pressed,
            frame.Released);

        /// <summary>Steps one player by one tick; the frame already carries look deltas in degrees.</summary>
        public static void StepPlayer(
            PlayerMoveComponent move,
            PlayerActionComponent action,
            in PlayerInputFrame frame,
            in TickContext tick)
        {
            PlayerActionState actions = default;

            if (action != null)
            {
                action.Step(frame, move.State);
                actions = action.State;
            }

            move.Step(frame, tick, actions);
        }
    }
}
