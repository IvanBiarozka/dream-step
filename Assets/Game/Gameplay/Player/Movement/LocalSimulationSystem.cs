using DreamDuelArena.Loop;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Offline fixed-step driver for the local player (training area). It turns frames into 60 Hz ticks: consume input,
    /// step the motor. Network matches use the Fish-Net tick bridge instead; this system is never registered there.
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

        public void TickFrame(float deltaTime)
        {
            accumulator += deltaTime;
            int steps = 0;
            while (accumulator >= TickDelta)
            {
                if (steps == MaxStepsPerFrame) { accumulator = 0f; break; } // a long stall must not trigger a catch-up burst
                StepOnce();
                accumulator -= TickDelta;
                steps++;
            }
        }

        private void StepOnce()
        {
            Tick++;
            if (!registry.TryGetLocal(out var local) || local.Move == null) return;
            var frame = input.Consume(Tick, Epoch);
            var scaled = new PlayerInputFrame(frame.Tick, frame.Epoch, frame.Sequence, frame.MoveX, frame.MoveY,
                frame.LookDeltaX * LookDegreesPerCount, frame.LookDeltaY * LookDegreesPerCount,
                frame.Held, frame.Pressed, frame.Released);
            local.Move.Step(scaled, new TickContext(Tick, Epoch, TickDelta));
        }
    }
}
