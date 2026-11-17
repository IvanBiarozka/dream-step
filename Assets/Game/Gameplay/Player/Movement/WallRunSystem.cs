using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Wall run and wall bounce. Entry is automatic for an airborne player moving forward along a wall marked
    /// with WallRunSurfaceComponent. The run
    /// keeps the entry height and speed with no time limit, and ends at the end of the wall, on landing, without
    /// forward input or by a bounce. After a bounce the wall stays locked until the player has left it.
    /// </summary>
    public sealed class WallRunSystem
    {
        private const float MinForwardInput = 0.1f;
        private const float MinDirectionSpeed = 1f; // below this a player has no meaningful direction of travel

        private readonly MotorSettings settings;
        private readonly KinematicMotor motor;

        public WallRunSystem(MotorSettings settings, KinematicMotor motor)
        {
            this.settings = settings;
            this.motor = motor;
        }

        /// <summary>
        /// Looks beside and in front of the direction of travel (the run direction on a wall, the facing
        /// direction for a standing player) for a near-vertical marked wall; lateral walls win.
        /// The camera direction does not matter.
        /// </summary>
        public WallContact Probe(in PlayerMoveState state)
        {
            Vector3 position = state.Position;
            Vector3 forward = state.IsWallRunning ? RunDirection(state) : Heading(state.Velocity, state.Yaw);
            Vector3 right = new Vector3(forward.z, 0f, -forward.x);

            if (TryProbe(position, right, out Vector3 normal) || TryProbe(position, -right, out normal))
                return new WallContact(true, normal, true);

            if (TryProbe(position, forward, out normal))
                return new WallContact(true, normal, false);

            return WallContact.None;
        }

        public void Evaluate(
            ref PlayerMoveState state,
            in WallContact contact,
            in PlayerInputFrame input,
            bool isAllowed,
            bool onGround,
            Vector3 velocity)
        {
            if (onGround || !contact.Found)
            {
                state.IsWallRunning = false;
                state.IsWallLockout = false;
                return;
            }

            if (state.IsWallRunning)
            {
                // A different wall face (the end of the wall, a corner) is not the wall being run along.
                bool isSameWall = Vector3.Dot(contact.Normal, state.WallNormal) >= settings.WallSameFaceDotMin;

                // The entry normal stays: an edge contact must not bend the run around the end of the wall.
                if (!contact.IsLateral || !isSameWall || !CanSustain(input, velocity))
                    state.IsWallRunning = false;

                return;
            }

            if (!isAllowed || state.IsWallLockout || !contact.IsLateral || !CanEnter(contact, input, velocity))
                return;

            state.IsWallRunning = true;
            state.WallNormal = contact.Normal;
            state.WallRunSpeed = Mathf.Max(HorizontalSpeed(velocity), settings.WallRunMinSpeed);
        }

        public void Cancel(ref PlayerMoveState state)
        {
            state.IsWallRunning = false;
        }

        /// <summary>
        /// Horizontal direction of the run along the wall: the velocity direction, or the facing direction
        /// when the player had almost no speed.
        /// </summary>
        public static Vector3 RunDirection(in PlayerMoveState state)
        {
            Vector3 tangent = Vector3.Cross(Vector3.up, state.WallNormal).normalized;
            float along = Vector3.Dot(new Vector3(state.Velocity.x, 0f, state.Velocity.z), tangent);

            if (Mathf.Abs(along) < MinDirectionSpeed)
                along = Vector3.Dot(Forward(state.Yaw), tangent);

            return along < 0f ? -tangent : tangent;
        }

        /// <summary>+1 when the wall is on the right of the run direction, -1 when it is on the left.</summary>
        public static float WallSide(in PlayerMoveState state)
        {
            Vector3 direction = RunDirection(state);
            Vector3 right = new Vector3(direction.z, 0f, -direction.x);

            return Vector3.Dot(right, state.WallNormal) < 0f ? 1f : -1f;
        }

        /// <summary>
        /// Runs along the wall at the speed it was caught with (at least WallRunMinSpeed) and at the entry height.
        /// </summary>
        public Vector3 RunVelocity(in PlayerMoveState state)
        {
            // No vertical velocity: the player keeps the height at which it caught the wall.
            return RunDirection(state) * state.WallRunSpeed - state.WallNormal * settings.WallStickSpeed;
        }

        /// <summary>
        /// Yaw change allowed this tick. The view may turn WallRunLookTowardWallDegrees toward the wall and
        /// WallRunLookAwayDegrees away from it, measured from the line of the run. A view that starts outside
        /// that range is brought back gradually.
        /// </summary>
        public float ConstrainYawDelta(in PlayerMoveState state, float lookDelta, float dt)
        {
            Vector3 direction = RunDirection(state);
            float runYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float side = WallSide(state);

            // Measured toward the wall: positive looks at the wall, negative away from it.
            float offset = side * Mathf.DeltaAngle(runYaw, state.Yaw);
            float min = -settings.WallRunLookAwayDegrees;
            float max = settings.WallRunLookTowardWallDegrees;
            float next;

            if (offset >= min && offset <= max)
            {
                next = Mathf.Clamp(offset + side * lookDelta, min, max);
            }
            else
            {
                float correction = settings.WallRunLookCorrectionDegreesPerSecond * dt;
                next = Mathf.MoveTowards(offset, Mathf.Clamp(offset, min, max), correction);
            }

            return side * (next - offset);
        }

        /// <summary>
        /// New pitch during a wall run: up and down are limited to WallRunLookPitchDegrees. A pitch that starts
        /// outside that range is brought back at the same gradual rate as the yaw.
        /// </summary>
        public float ConstrainPitch(float pitch, float lookDelta, float dt)
        {
            float limit = settings.WallRunLookPitchDegrees;

            if (Mathf.Abs(pitch) <= limit)
                return Mathf.Clamp(pitch + lookDelta, -limit, limit);

            float correction = settings.WallRunLookCorrectionDegreesPerSecond * dt;

            return Mathf.MoveTowards(pitch, Mathf.Clamp(pitch, -limit, limit), correction);
        }

        /// <summary>
        /// Pushes off the wall, adds a little speed along it (up to a cap) and locks re-entry until separation.
        /// </summary>
        public void Bounce(ref PlayerMoveState state, in WallContact contact, ref Vector3 velocity)
        {
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 along = Vector3.ProjectOnPlane(horizontal, contact.Normal);
            float speed = along.magnitude;

            if (speed > MinDirectionSpeed)
            {
                float raised = Mathf.Min(speed + settings.WallJumpSpeedBonus, settings.WallJumpSpeedCap);
                along *= Mathf.Max(speed, raised) / speed;
            }

            velocity = along + contact.Normal * settings.WallJumpAwaySpeed + Vector3.up * settings.WallJumpUpSpeed;
            state.IsWallRunning = false;
            state.IsWallLockout = true;
        }

        private bool TryProbe(Vector3 position, Vector3 direction, out Vector3 normal)
        {
            normal = Vector3.zero;
            float distance = settings.WallProbeDistance + settings.SkinWidth;

            if (!motor.Cast(position, direction, distance, out RaycastHit hit))
                return false;

            if (Mathf.Abs(hit.normal.y) > settings.WallMaxNormalY)
                return false;

            // Only marked walls can be run along or bounced off.
            if (!hit.collider.TryGetComponent(out WallRunSurfaceComponent _))
                return false;

            normal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;

            return true;
        }

        private bool CanEnter(in WallContact contact, in PlayerInputFrame input, Vector3 velocity)
        {
            if (input.MoveY < MinForwardInput)
                return false;

            float speed = HorizontalSpeed(velocity);

            // A standing jump has no direction yet; otherwise the player must move along the wall, not into it.
            if (speed < MinDirectionSpeed)
                return true;

            Vector3 direction = new Vector3(velocity.x, 0f, velocity.z) / speed;

            return Mathf.Abs(Vector3.Dot(direction, contact.Normal)) <= settings.WallAlongDotMax;
        }

        private bool CanSustain(in PlayerInputFrame input, Vector3 velocity)
        {
            return input.MoveY >= MinForwardInput && HorizontalSpeed(velocity) >= settings.WallRunExitSpeed;
        }

        private static Vector3 Heading(Vector3 velocity, float yaw)
        {
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);

            return horizontal.magnitude >= MinDirectionSpeed ? horizontal.normalized : Forward(yaw);
        }

        private static float HorizontalSpeed(Vector3 velocity) => new Vector2(velocity.x, velocity.z).magnitude;

        private static Vector3 Forward(float yaw)
        {
            float radians = yaw * Mathf.Deg2Rad;

            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }
    }
}
