using System;

namespace DreamDuelArena.Loop
{
    public sealed class AppLoop
    {
        private Registration[] systems = Array.Empty<Registration>();

        /// <summary>Adds a system to the end of the frame order. Dispose the result to unregister it.</summary>
        public IDisposable Register(IFrameSystem system)
        {
            if (system == null)
                throw new ArgumentNullException(nameof(system));

            foreach (Registration item in systems)
            {
                if (ReferenceEquals(item.System, system))
                    throw new InvalidOperationException("Frame system is already registered.");
            }

            Registration registration = new Registration(this, system);
            Registration[] next = new Registration[systems.Length + 1];
            Array.Copy(systems, next, systems.Length);
            next[systems.Length] = registration;
            systems = next;
            return registration;
        }

        public void Tick(float deltaTime)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));

            // Registration changes take effect safely without allocating during a stable frame.
            Registration[] frame = systems;

            for (int i = 0; i < frame.Length; i++)
            {
                if (frame[i].Active)
                    frame[i].System.TickFrame(deltaTime);
            }
        }

        private void Remove(Registration registration)
        {
            int index = Array.IndexOf(systems, registration);

            if (index < 0)
                return;

            Registration[] next = new Registration[systems.Length - 1];
            Array.Copy(systems, 0, next, 0, index);
            Array.Copy(systems, index + 1, next, index, systems.Length - index - 1);
            systems = next;
        }

        private sealed class Registration : IDisposable
        {
            public readonly IFrameSystem System;
            private readonly AppLoop owner;

            public bool Active { get; private set; } = true;

            public Registration(AppLoop owner, IFrameSystem system)
            {
                this.owner = owner;
                System = system;
            }

            public void Dispose()
            {
                if (!Active)
                    return;

                Active = false;
                owner.Remove(this);
            }
        }
    }
}
