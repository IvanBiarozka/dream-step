using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace DreamDuelArena.Gameplay.Player
{
    using Application = UnityEngine.Application;

    /// <summary>Creates player entities, registers their component set and removes it on despawn.</summary>
    public sealed class PlayerEntityFactory : IDisposable
    {
        private readonly PlayerRegistry registry;
        private readonly List<SpawnedPlayer> spawned = new List<SpawnedPlayer>(PlayerRegistry.MaxPlayers);
        private bool isDisposed;

        public PlayerEntityFactory(PlayerRegistry registry)
        {
            this.registry = registry;
        }

        /// <summary>Instantiates the prefab and registers it; on any failure nothing is left behind.</summary>
        public SpawnedPlayer Spawn(
            GameObject prefab,
            EntityId id,
            bool isLocal,
            InputActionAsset controls = null,
            Transform parent = null)
        {
            if (isDisposed)
                throw new ObjectDisposedException(nameof(PlayerEntityFactory));

            if (prefab == null)
                throw new ArgumentNullException(nameof(prefab));

            GameObject instance = Object.Instantiate(prefab, parent);

            try
            {
                return Register(instance, id, isLocal, controls);
            }
            catch
            {
                DestroyInstance(instance);
                throw;
            }
        }

        public void Dispose()
        {
            if (isDisposed)
                return;

            isDisposed = true;

            for (int i = spawned.Count - 1; i >= 0; i--)
                spawned[i].Dispose();
        }

        private SpawnedPlayer Register(GameObject instance, EntityId id, bool isLocal, InputActionAsset controls)
        {
            PlayerInputComponent input = instance.GetComponent<PlayerInputComponent>();

            if (input == null)
                throw new InvalidOperationException("Player prefab needs PlayerInputComponent.");

            PlayerMoveComponent move = instance.GetComponent<PlayerMoveComponent>();
            PlayerActionComponent action = instance.GetComponent<PlayerActionComponent>();

            // Register first: a rejected duplicate must not leave bindings behind.
            IDisposable registration = registry.Register(new PlayerEntity(id, isLocal, input, move, action));
            SpawnedPlayer player = new SpawnedPlayer(this, instance, id, registration);

            try
            {
                input.Initialize(id, isLocal, controls);
            }
            catch
            {
                registration.Dispose();
                throw;
            }

            spawned.Add(player);
            return player;
        }

        private void Forget(SpawnedPlayer player) => spawned.Remove(player);

        private static void DestroyInstance(GameObject instance)
        {
            if (instance == null)
                return;

            if (Application.isPlaying)
                Object.Destroy(instance);
            else
                Object.DestroyImmediate(instance);
        }

        public sealed class SpawnedPlayer : IDisposable
        {
            private readonly PlayerEntityFactory owner;
            private readonly IDisposable registration;
            private bool isDisposed;

            public GameObject GameObject { get; }
            public EntityId Id { get; }

            internal SpawnedPlayer(
                PlayerEntityFactory owner,
                GameObject gameObject,
                EntityId id,
                IDisposable registration)
            {
                this.owner = owner;
                GameObject = gameObject;
                Id = id;
                this.registration = registration;
            }

            public void Dispose()
            {
                if (isDisposed)
                    return;

                isDisposed = true;
                registration.Dispose();
                owner.Forget(this);
                DestroyInstance(GameObject);
            }
        }
    }
}
