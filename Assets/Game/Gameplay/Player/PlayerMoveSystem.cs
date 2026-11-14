using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>The only writer of PlayerMoveState. Pure function of (state, input, tick, world): replays reproduce it exactly.</summary>
    public sealed class PlayerMoveSystem
    {
        private const float GroundProbe = 0.05f;
        private const float MaxPitch = 89f;

        private readonly MotorSettings settings;
        private readonly KinematicMotor motor;

        public PlayerMoveSystem(MotorSettings settings, PhysicsScene scene)
        {
            this.settings = settings;
            motor = new KinematicMotor(settings, scene);
        }

        public void Step(ref PlayerMoveState state, in PlayerInputFrame input, in TickContext tick)
        {
            float dt = tick.DeltaTime;
            state.Yaw += input.LookDeltaX;
            state.Pitch = Mathf.Clamp(state.Pitch + input.LookDeltaY, -MaxPitch, MaxPitch);

            bool onGround = motor.ProbeGround(state.Position, GroundProbe, out var ground);
            var groundNormal = onGround ? ground.normal : Vector3.up;

            float sin = Mathf.Sin(state.Yaw * Mathf.Deg2Rad), cos = Mathf.Cos(state.Yaw * Mathf.Deg2Rad);
            var wish = new Vector3(input.MoveX * cos + input.MoveY * sin, 0f, input.MoveY * cos - input.MoveX * sin);
            if (wish.sqrMagnitude > 1f) wish.Normalize();

            if (input.WasPressed(InputButtons.Jump)) state.JumpBufferTicks = settings.JumpBufferTicks;
            bool jumped = false;
            var velocity = state.Velocity;
            if (state.JumpBufferTicks > 0)
            {
                if (onGround || state.CoyoteTicks > 0)
                {
                    velocity.y = settings.JumpSpeed;
                    state.JumpBufferTicks = 0;
                    state.CoyoteTicks = 0;
                    jumped = true;
                }
                else state.JumpBufferTicks--;
            }

            var horizontal = new Vector3(velocity.x, 0f, velocity.z);
            horizontal = Vector3.MoveTowards(horizontal, wish * settings.GroundSpeed,
                (onGround ? settings.GroundAcceleration : settings.AirAcceleration) * dt);
            if (onGround && !jumped)
            {
                // Follow the slope at full horizontal speed.
                float speed = horizontal.magnitude;
                var along = Vector3.ProjectOnPlane(horizontal, groundNormal);
                velocity = along.sqrMagnitude > MinSqr ? along.normalized * speed : Vector3.zero;
            }
            else
            {
                velocity = new Vector3(horizontal.x, Mathf.Max(velocity.y + settings.Gravity * dt, settings.MaxFallSpeed), horizontal.z);
            }

            var position = state.Position;
            var delta = velocity * dt;
            if (onGround && !jumped) motor.SlideWithStep(ref position, ref velocity, delta);
            else motor.Slide(ref position, ref velocity, delta);

            bool grounded = motor.ProbeGround(position, GroundProbe, out ground);
            if (!grounded && onGround && !jumped && motor.ProbeGround(position, settings.StepHeight, out ground))
            {
                // Walking down a ramp or off a small ledge keeps contact instead of hopping.
                position.y -= ground.distance - settings.SkinWidth;
                grounded = true;
            }
            if (grounded && velocity.y < 0f) velocity.y = 0f;

            state.Position = position;
            state.Velocity = velocity;
            state.Grounded = grounded;
            if (grounded) state.CoyoteTicks = settings.CoyoteTicks;
            else if (state.CoyoteTicks > 0 && !jumped) state.CoyoteTicks--;
        }

        private const float MinSqr = 1e-8f;
    }
}
