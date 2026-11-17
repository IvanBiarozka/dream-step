using DreamDuelArena.Loop;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Offline fixed-step driver for the local player (training area). It turns frames into 60 Hz ticks:
    /// consume input, step the motor. Network matches use the Fish-Net tick bridge; it is never registered there.
    /// </summary>
    public sealed class LocalSimulationSystem : IFrameSystem
    {
        public const float TickDelta = 1f / 60f;
        public const uint Epoch = 1;

        private const int MaxStepsPerFrame = 5;

        // Mouse counts to degrees until the settings task (T16) provides a user-set sensitivity.
        private const float LookDegreesPerCount = 0.1f;

        private readonly PlayerRegistry registry;
        private readonly InputCollectSystem input;
        private float accumulator;

        public uint Tick { get; private set; }

        /// <summary>Fraction of the next tick already elapsed; used to interpolate rendering.</summary>
        public float Alpha => accumulator / TickDelta;

        public LocalSimulationSystem(PlayerRegistry registry, InputCollectSystem input)
        {
            this.registry = registry;
            this.input = input;
        }

        /// <summary>Runs the fixed ticks the elapsed time covers; a long stall drops the backlog.</summary>
        public void TickFrame(float deltaTime)
        {
            accumulator += deltaTime;
            int steps = 0;

            while (accumulator >= TickDelta)
            {
                // A long stall must not trigger a catch-up burst.
                if (steps == MaxStepsPerFrame)
                {
                    accumulator = 0f;
                    break;
                }

                StepOnce();
                accumulator -= TickDelta;
                steps++;
            }
        }

        private void StepOnce()
        {
            Tick++;

            if (!registry.TryGetLocal(out PlayerEntity local) || local.Move == null)
                return;

            PlayerInputFrame frame = input.Consume(Tick, Epoch);
            PlayerInputFrame scaled = new PlayerInputFrame(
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

            PlayerActionState actions = default;

            if (local.Action != null)
            {
                local.Action.Step(scaled, local.Move.State);
                actions = local.Action.State;
            }

            local.Move.Step(scaled, new TickContext(Tick, Epoch, TickDelta), actions);
        }
    }
}
