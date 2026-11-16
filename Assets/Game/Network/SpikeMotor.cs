using UnityEngine;

namespace DreamDuelArena.Network
{
    /// <summary>Hand-managed state of the spike capsule: everything the replay has to restore.</summary>
    public struct SpikeState
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Yaw;
        public ushort DashTicksLeft;
        public ushort DashCooldownTicks;
    }

    public readonly struct SpikeCommand
    {
        public readonly float MoveX;
        public readonly float MoveY;
        public readonly float YawDelta;
        public readonly bool Jump;
        public readonly bool Dash;

        public SpikeCommand(float moveX, float moveY, float yawDelta, bool jump, bool dash)
        {
            MoveX = moveX;
            MoveY = moveY;
            YawDelta = yawDelta;
            Jump = jump;
            Dash = dash;
        }
    }

    /// <summary>
    /// Draft kinematic motor on flat ground: no Rigidbody/NetworkTransform, only the state above.
    /// Replaced by the T04 motor.
    /// </summary>
    public static class SpikeMotor
    {
        public const float GroundSpeed = 8f;
        public const float GroundAcceleration = 60f;
        public const float JumpSpeed = 9f;
        public const float Gravity = -25f;
        public const float DashSpeed = 20f;
        public const ushort DashTicks = 8;
        public const ushort DashCooldown = 90;

        private const float MinDirectionSqrMagnitude = 0.0001f;

        public static void Step(ref SpikeState s, in SpikeCommand c, float dt)
        {
            s.Yaw += c.YawDelta;

            float sin = Mathf.Sin(s.Yaw * Mathf.Deg2Rad);
            float cos = Mathf.Cos(s.Yaw * Mathf.Deg2Rad);
            Vector3 wish = new Vector3(c.MoveX * cos + c.MoveY * sin, 0f, c.MoveY * cos - c.MoveX * sin);

            if (wish.sqrMagnitude > 1f)
                wish.Normalize();

            if (s.DashCooldownTicks > 0)
                s.DashCooldownTicks--;

            if (c.Dash && s.DashCooldownTicks == 0 && s.DashTicksLeft == 0)
            {
                s.DashTicksLeft = DashTicks;
                s.DashCooldownTicks = DashCooldown;
            }

            bool grounded = s.Position.y <= 0f && s.Velocity.y <= 0f;

            if (s.DashTicksLeft > 0)
            {
                Vector3 forward = wish.sqrMagnitude > MinDirectionSqrMagnitude
                    ? wish.normalized
                    : new Vector3(sin, 0f, cos);
                s.Velocity = new Vector3(forward.x * DashSpeed, 0f, forward.z * DashSpeed);
                s.DashTicksLeft--;
            }
            else
            {
                Vector3 horizontal = new Vector3(s.Velocity.x, 0f, s.Velocity.z);
                horizontal = Vector3.MoveTowards(horizontal, wish * GroundSpeed, GroundAcceleration * dt);
                s.Velocity = new Vector3(horizontal.x, s.Velocity.y + Gravity * dt, horizontal.z);

                if (grounded && c.Jump)
                    s.Velocity.y = JumpSpeed;
            }

            s.Position += s.Velocity * dt;

            if (s.Position.y < 0f)
            {
                s.Position.y = 0f;

                if (s.Velocity.y < 0f)
                    s.Velocity.y = 0f;
            }
        }
    }
}
