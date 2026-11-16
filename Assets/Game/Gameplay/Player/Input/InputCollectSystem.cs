using DreamDuelArena.Loop;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Frame pass applies input-context changes at one defined point; the tick pipeline calls
    /// Consume once per new simulation tick. Replayed ticks reuse stored frames and never Consume.
    /// </summary>
    public sealed class InputCollectSystem : IFrameSystem
    {
        private readonly PlayerRegistry registry;

        public InputCollectSystem(PlayerRegistry registry)
        {
            this.registry = registry;
        }

        public void TickFrame(float deltaTime)
        {
            for (int i = 0; i < registry.Count; i++)
            {
                PlayerEntity entity = registry[i];

                if (entity.IsLocal)
                    entity.Input.ApplyContext();
            }
        }

        public void SetContext(InputContext context)
        {
            if (registry.TryGetLocal(out PlayerEntity local))
                local.Input.RequestContext(context);
        }

        public PlayerInputFrame Consume(uint tick, uint epoch)
        {
            if (!registry.TryGetLocal(out PlayerEntity local))
                return CreateNeutralFrame(tick, epoch);

            local.Input.ApplyContext();
            return local.Input.Buffer.Consume(tick, epoch);
        }

        private static PlayerInputFrame CreateNeutralFrame(uint tick, uint epoch) => new PlayerInputFrame(
            tick,
            epoch,
            0,
            0f,
            0f,
            0f,
            0f,
            InputButtons.None,
            InputButtons.None,
            InputButtons.None);
    }
}
