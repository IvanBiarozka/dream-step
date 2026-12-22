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

            Vector3 position = local.Move.RenderPosition(simulation.Alpha) + Vector3.up * EyeHeight;
            camera.SetPositionAndRotation(position, ViewRotation(local.Move));
        }

        /// <summary>Where the eyes of a player look, with the calmed lean; the network camera uses it too.</summary>
        public static Quaternion ViewRotation(PlayerMoveComponent move)
        {
            PlayerMoveState state = move.State;
            Quaternion look = Quaternion.Euler(-state.Pitch, state.Yaw, 0f);

            return ApplyLean(move, look);
        }

        /// <summary>
        /// While the body leans, the look direction turns in the plane tilted by the same angle, but the view
        /// itself rolls only CameraTiltFactor of it, so the picture stays calmer than the body.
        /// </summary>
        private static Quaternion ApplyLean(PlayerMoveComponent move, Quaternion look)
        {
            float roll = move.BodyRoll;

            if (Mathf.Approximately(roll, 0f))
                return look;

            Quaternion tilted = Quaternion.AngleAxis(roll, move.LeanAxis) * look;
            float calming = -roll * (1f - move.Settings.CameraTiltFactor);

            return tilted * Quaternion.Euler(0f, 0f, calming);
        }
    }
}
