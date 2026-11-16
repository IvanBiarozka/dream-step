using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Holds the motor state and settings of one player. The loop calls Step;
    /// the transform only mirrors the state.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerMoveComponent : MonoBehaviour
    {
        [SerializeField] private MovementConfig config;

        private PlayerMoveSystem system;
        private PlayerMoveState state;
        private Vector3 renderFrom;

        public ref readonly PlayerMoveState State => ref state;

        public void Initialize(Vector3 position, float yaw)
        {
            state = new PlayerMoveState { Position = position, Yaw = yaw };
            renderFrom = position;
            MotorSettings settings = config != null ? config.Settings : new MotorSettings();
            system = new PlayerMoveSystem(settings, gameObject.scene.GetPhysicsScene());
            ApplyTransform();
        }

        public void Step(in PlayerInputFrame input, in TickContext tick)
        {
            renderFrom = state.Position;
            system.Step(ref state, input, tick);
            ApplyTransform();
        }

        /// <summary>Position between the previous and current tick for rendering; never feeds the simulation.</summary>
        public Vector3 RenderPosition(float alpha) => Vector3.Lerp(renderFrom, state.Position, Mathf.Clamp01(alpha));

        public PlayerSnapshot Capture() => new PlayerSnapshot(state);

        public void Restore(in PlayerSnapshot snapshot)
        {
            state = snapshot.Move;
            renderFrom = state.Position;
            ApplyTransform();
        }

        private void ApplyTransform()
        {
            transform.SetPositionAndRotation(state.Position, Quaternion.Euler(0f, state.Yaw, 0f));
        }
    }
}
