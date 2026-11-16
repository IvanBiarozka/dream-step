using DreamDuelArena.Loop;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// First-person camera of the local player. Presentation only: reads the motor state,
    /// writes the camera transform.
    /// </summary>
    public sealed class PlayerCameraSystem : IFrameSystem
    {
        public const float EyeHeight = 1.6f;

        private readonly PlayerRegistry registry;
        private readonly LocalSimulationSystem simulation;
        private readonly Transform camera;

        public PlayerCameraSystem(PlayerRegistry registry, LocalSimulationSystem simulation, Transform camera)
        {
            this.registry = registry;
            this.simulation = simulation;
            this.camera = camera;
        }

        public void TickFrame(float deltaTime)
        {
            if (camera == null || !registry.TryGetLocal(out PlayerEntity local) || local.Move == null)
                return;

            PlayerMoveState state = local.Move.State;
            Vector3 position = local.Move.RenderPosition(simulation.Alpha) + Vector3.up * EyeHeight;
            Quaternion rotation = Quaternion.Euler(-state.Pitch, state.Yaw, 0f);

            camera.SetPositionAndRotation(position, rotation);
        }
    }
}
