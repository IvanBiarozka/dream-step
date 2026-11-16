using System;
using System.Collections.Generic;

namespace DreamDuelArena.Loop
{
    /// <summary>Owns frame registrations for one DI scope.</summary>
    public sealed class FrameSystemGroup : IDisposable
    {
        private readonly AppLoop loop;
        private readonly List<IDisposable> registrations = new List<IDisposable>();
        private bool isDisposed;

        public FrameSystemGroup(AppLoop loop)
        {
            this.loop = loop;
        }

        public void Add(IFrameSystem system)
        {
            if (isDisposed)
                throw new ObjectDisposedException(nameof(FrameSystemGroup));

            registrations.Add(loop.Register(system));
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;

            foreach (IDisposable item in registrations)
                item.Dispose();

            registrations.Clear();
        }
    }
}
