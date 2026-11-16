using DreamDuelArena.Loop;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Leans the visible body away from the wall while the player wall runs and straightens it afterwards.
    /// Presentation only: it reads the motor state and never feeds the simulation.
    /// </summary>
    public sealed class PlayerBodyTiltSystem : IFrameSystem
    {
        private readonly PlayerRegistry registry;

        public PlayerBodyTiltSystem(PlayerRegistry registry)
        {
            this.registry = registry;
        }

        public void TickFrame(float deltaTime)
        {
            for (int i = 0; i < registry.Count; i++)
            {
                PlayerMoveComponent move = registry[i].Move;

                if (move != null)
                    Tilt(move, deltaTime);
            }
        }

        private static void Tilt(PlayerMoveComponent move, float deltaTime)
        {
            PlayerMoveState state = move.State;
            float target = TargetRoll(state, move.Settings);
            float maxStep = move.Settings.TiltDegreesPerSecond * deltaTime;
            float roll = Mathf.MoveTowards(move.BodyRoll, target, maxStep);
            Vector3 axis = state.IsWallRunning ? WallRunSystem.RunDirection(state) : move.LeanAxis;

            move.SetBodyLean(roll, axis);
        }

        /// <summary>Positive roll turns the top to the left, so a wall on the right gives +, on the left -.</summary>
        private static float TargetRoll(in PlayerMoveState state, MotorSettings settings)
        {
            if (!state.IsWallRunning)
                return 0f;

            return WallRunSystem.WallSide(state) * settings.WallRunTiltDegrees;
        }
    }
}
