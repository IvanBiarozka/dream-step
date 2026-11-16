using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Wall run and wall bounce. Entry is automatic for an airborne player moving forward along a wall; the run
    /// has no time limit and ends at the end of the wall, on landing, without forward input or by a bounce.
    /// After a bounce the same wall cannot be entered again until the player has left it.
    /// </summary>
    public sealed class WallRunSystem
    {
        private const float MinForwardInput = 0.1f;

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
        }

        public void Cancel(ref PlayerMoveState state)
        {
            state.IsWallRunning = false;
        }

        /// <summary>Runs along the wall at a steady speed with reduced gravity and a light push into it.</summary>
        public Vector3 RunVelocity(in PlayerMoveState state, Vector3 velocity, float dt)
        {
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 tangent = Vector3.Cross(Vector3.up, state.WallNormal).normalized;

            if (Vector3.Dot(tangent, horizontal) < 0f)
                tangent = -tangent;

            float speed = Mathf.Clamp(horizontal.magnitude, settings.WallRunMinSpeed, settings.WallRunMaxSpeed);
            float fall = velocity.y + settings.Gravity * settings.WallRunGravityScale * dt;
            float vertical = Mathf.Max(fall, settings.WallRunMaxFallSpeed);

            return tangent * speed - state.WallNormal * settings.WallStickSpeed + Vector3.up * vertical;
        }

        /// <summary>Pushes off the wall, keeps the speed along it and locks re-entry until separation.</summary>
        public void Bounce(ref PlayerMoveState state, in WallContact contact, ref Vector3 velocity)
        {
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 along = Vector3.ProjectOnPlane(horizontal, contact.Normal);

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
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            float speed = horizontal.magnitude;

            if (speed < settings.WallRunMinSpeed || input.MoveY < MinForwardInput)
                return false;

            // Moving along the wall, not into it.
            return Mathf.Abs(Vector3.Dot(horizontal / speed, contact.Normal)) <= settings.WallAlongDotMax;
        }

        private bool CanSustain(in PlayerInputFrame input, Vector3 velocity)
        {
            float speed = new Vector2(velocity.x, velocity.z).magnitude;

            return input.MoveY >= MinForwardInput && speed >= settings.WallRunExitSpeed;
        }
    }
}
