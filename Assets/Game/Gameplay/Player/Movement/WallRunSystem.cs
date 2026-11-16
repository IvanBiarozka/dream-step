using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Wall run and wall bounce. Entry is automatic for an airborne player moving forward along a wall. The run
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

        /// <summary>Looks beside and in front of the player for a near-vertical wall; lateral walls win.</summary>
        public WallContact Probe(Vector3 position, float yaw)
        {
            float radians = yaw * Mathf.Deg2Rad;
            Vector3 right = new Vector3(Mathf.Cos(radians), 0f, -Mathf.Sin(radians));
            Vector3 forward = new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));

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
                state.WallNormal = contact.Normal;

                if (!contact.IsLateral || !CanSustain(input, velocity))
                    state.IsWallRunning = false;

                return;
            }

            if (state.IsWallLockout || !contact.IsLateral || !CanEnter(contact, input, velocity))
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
        /// Runs along the wall at the speed it was caught with (at least WallRunMinSpeed) and at the entry height.
        /// Direction follows the velocity, or the facing direction when the player had almost no speed.
        /// </summary>
        public Vector3 RunVelocity(in PlayerMoveState state, Vector3 velocity)
        {
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 tangent = Vector3.Cross(Vector3.up, state.WallNormal).normalized;
            float along = Vector3.Dot(horizontal, tangent);

            if (Mathf.Abs(along) < MinDirectionSpeed)
                along = Vector3.Dot(Forward(state.Yaw), tangent);

            if (along < 0f)
                tangent = -tangent;

            // No vertical velocity: the player keeps the height at which it caught the wall.
            return tangent * state.WallRunSpeed - state.WallNormal * settings.WallStickSpeed;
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

        private static float HorizontalSpeed(Vector3 velocity) => new Vector2(velocity.x, velocity.z).magnitude;

        private static Vector3 Forward(float yaw)
        {
            float radians = yaw * Mathf.Deg2Rad;

            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }
    }
}
