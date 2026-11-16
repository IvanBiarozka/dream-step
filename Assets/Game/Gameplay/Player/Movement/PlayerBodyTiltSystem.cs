using DreamDuelArena.Loop;
using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Leans the visible body away from the wall while the player wall runs and straightens it afterwards.
    /// Presentation only: it reads the motor state and never feeds the simulation or the camera.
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
            float target = TargetRoll(move.State, move.Settings);
            float maxStep = move.Settings.TiltDegreesPerSecond * deltaTime;
            float roll = Mathf.MoveTowards(move.BodyRoll, target, maxStep);

            move.SetBodyRoll(roll);
        }

        /// <summary>A wall on the right leans the body left (negative roll), on the left leans it right.</summary>
        private static float TargetRoll(in PlayerMoveState state, MotorSettings settings)
        {
            if (!state.IsWallRunning)
                return 0f;

            float radians = state.Yaw * Mathf.Deg2Rad;
            Vector3 right = new Vector3(Mathf.Cos(radians), 0f, -Mathf.Sin(radians));
            float side = Vector3.Dot(right, state.WallNormal);

            return side < 0f ? -settings.WallRunTiltDegrees : settings.WallRunTiltDegrees;
        }
    }
}
