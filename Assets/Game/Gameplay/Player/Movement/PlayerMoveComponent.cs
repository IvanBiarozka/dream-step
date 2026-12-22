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
        [SerializeField] private Transform body;

        private PlayerMoveSystem system;
        private PlayerMoveState state;
        private Vector3 renderFrom;

        public ref readonly PlayerMoveState State => ref state;
        public MotorSettings Settings { get; private set; }

        /// <summary>Presentation only: lean of the visible body in degrees around LeanAxis.</summary>
        public float BodyRoll { get; private set; }

        public Vector3 LeanAxis { get; private set; } = Vector3.forward;

        /// <summary>The visible body under the root; presentation may move it, the simulation never reads it.</summary>
        public Transform Body => body;

        public void Initialize(Vector3 position, float yaw)
        {
            state = new PlayerMoveState { Position = position, Yaw = yaw };
            renderFrom = position;
            Settings = config != null ? config.Settings : new MotorSettings();
            system = new PlayerMoveSystem(Settings, gameObject.scene.GetPhysicsScene());
            ApplyTransform();
        }

        /// <summary>Server only: a fresh motor state at a round spawn; the reconcile sends it to the owner.</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            state = new PlayerMoveState { Position = position, Yaw = yaw };
            renderFrom = position;
            ApplyTransform();
        }

        public void Step(in PlayerInputFrame input, in TickContext tick) => Step(input, tick, default);

        public void Step(in PlayerInputFrame input, in TickContext tick, in PlayerActionState actions)
        {
            renderFrom = state.Position;
            system.Step(ref state, input, tick, actions);
            ApplyTransform();
        }

        /// <summary>Position between the previous and current tick for rendering; never feeds the simulation.</summary>
        public Vector3 RenderPosition(float alpha) => Vector3.Lerp(renderFrom, state.Position, Mathf.Clamp01(alpha));

        /// <summary>The motor part only; use PlayerEntity.Capture for the whole player.</summary>
        public PlayerSnapshot Capture() => new PlayerSnapshot(state);

        public void Restore(in PlayerSnapshot snapshot)
        {
            state = snapshot.Move;
            renderFrom = state.Position;
            ApplyTransform();
        }

        /// <summary>Leans the body around a world axis (the line of the run) without touching the camera.</summary>
        public void SetBodyLean(float degrees, Vector3 axis)
        {
            BodyRoll = degrees;
            LeanAxis = axis;

            if (body != null)
                body.rotation = Quaternion.AngleAxis(degrees, axis) * transform.rotation;
        }

        private void ApplyTransform()
        {
            transform.SetPositionAndRotation(state.Position, Quaternion.Euler(0f, state.Yaw, 0f));
        }
    }
}
