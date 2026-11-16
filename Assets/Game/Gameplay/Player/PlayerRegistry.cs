using System;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>Bounded typed list of the players of one match, in registration order.</summary>
    public sealed class PlayerRegistry
    {
        public const int MaxPlayers = 2;

        private readonly PlayerEntity[] entities = new PlayerEntity[MaxPlayers];
        private readonly Registration[] handles = new Registration[MaxPlayers];

        public int Count { get; private set; }

        public PlayerEntity this[int index]
        {
            get
            {
                if ((uint)index >= (uint)Count)
                    throw new ArgumentOutOfRangeException(nameof(index));

                return entities[index];
            }
        }

        /// <summary>Adds a player and returns the handle whose Dispose removes it again.</summary>
        public IDisposable Register(in PlayerEntity entity)
        {
            if (entity.Input == null)
                throw new ArgumentException("Player entity needs an input component.", nameof(entity));

            if (Count == MaxPlayers)
                throw new InvalidOperationException("The registry already holds the maximum number of players.");

            if (TryGet(entity.Id, out _))
                throw new InvalidOperationException("Player is already registered.");

            if (entity.IsLocal && TryGetLocal(out _))
                throw new InvalidOperationException("A local player is already registered.");

            Registration handle = new Registration(this, entity.Id);
            entities[Count] = entity;
            handles[Count] = handle;
            Count++;

            return handle;
        }

        public bool TryGet(EntityId id, out PlayerEntity entity)
        {
            for (int i = 0; i < Count; i++)
            {
                if (entities[i].Id.Equals(id))
                {
                    entity = entities[i];
                    return true;
                }
            }

            entity = default;
            return false;
        }

        public bool TryGetLocal(out PlayerEntity entity)
        {
            for (int i = 0; i < Count; i++)
            {
                if (entities[i].IsLocal)
                {
                    entity = entities[i];
                    return true;
                }
            }

            entity = default;
            return false;
        }

        private void Remove(Registration handle)
        {
            for (int i = 0; i < Count; i++)
            {
                if (!ReferenceEquals(handles[i], handle))
                    continue;

                ShiftDown(i);
                Count--;
                entities[Count] = default;
                handles[Count] = null;
                return;
            }
        }

        private void ShiftDown(int index)
        {
            for (int j = index + 1; j < Count; j++)
            {
                entities[j - 1] = entities[j];
                handles[j - 1] = handles[j];
            }
        }

        private sealed class Registration : IDisposable
        {
            public readonly EntityId Id;
            private readonly PlayerRegistry owner;
            private bool isDisposed;

            public Registration(PlayerRegistry owner, EntityId id)
            {
                this.owner = owner;
                Id = id;
            }

            public void Dispose()
            {
                if (isDisposed)
                    return;

                isDisposed = true;
                owner.Remove(this);
            }
        }
    }
}
