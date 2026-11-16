using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// The only writer of PlayerMoveState. Pure function of (state, input, tick, world):
    /// replays reproduce it exactly.
    /// </summary>
    public sealed class PlayerMoveSystem
    {
        private const float GroundProbe = 0.05f;
        private const float MaxPitch = 89f;
        private const float MaxWishSqrMagnitude = 1f; // diagonal input must not be faster than straight input
        private const float MinSlopeSqrMagnitude = 1e-8f;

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

            bool onGround = motor.ProbeGround(state.Position, GroundProbe, out RaycastHit ground);
            Vector3 groundNormal = onGround ? ground.normal : Vector3.up;
            Vector3 wish = ComputeWish(state.Yaw, input);

            Vector3 velocity = state.Velocity;
            bool jumped = HandleJump(ref state, input, onGround, ref velocity);
            velocity = ComputeVelocity(velocity, wish, groundNormal, onGround, jumped, dt);

            // A grounded tick that did not jump may climb steps and snap down to ramps.
            bool canStep = onGround && !jumped;
            Vector3 position = state.Position;
            Vector3 delta = velocity * dt;

            if (canStep)
                motor.SlideWithStep(ref position, ref velocity, delta);
            else
                motor.Slide(ref position, ref velocity, delta);

            bool grounded = motor.ProbeGround(position, GroundProbe, out ground);

            if (!grounded && canStep && motor.ProbeGround(position, settings.StepHeight, out ground))
            {
                // Walking down a ramp or off a small ledge keeps contact instead of hopping.
                position.y -= ground.distance - settings.SkinWidth;
                grounded = true;
            }

            if (grounded && velocity.y < 0f)
                velocity.y = 0f;

            state.Position = position;
            state.Velocity = velocity;
            state.Grounded = grounded;

            if (grounded)
                state.CoyoteTicks = settings.CoyoteTicks;
            else if (state.CoyoteTicks > 0 && !jumped)
                state.CoyoteTicks--;
        }

        /// <summary>Input axes rotated by yaw into a world-space direction of at most unit length.</summary>
        private static Vector3 ComputeWish(float yaw, in PlayerInputFrame input)
        {
            float sin = Mathf.Sin(yaw * Mathf.Deg2Rad);
            float cos = Mathf.Cos(yaw * Mathf.Deg2Rad);
            float x = input.MoveX * cos + input.MoveY * sin;
            float z = input.MoveY * cos - input.MoveX * sin;
            Vector3 wish = new Vector3(x, 0f, z);

            if (wish.sqrMagnitude > MaxWishSqrMagnitude)
                wish.Normalize();

            return wish;
        }

        /// <summary>Buffers a jump press and spends it when on the ground or inside the coyote window.</summary>
        private bool HandleJump(
            ref PlayerMoveState state,
            in PlayerInputFrame input,
            bool onGround,
            ref Vector3 velocity)
        {
            if (input.WasPressed(InputButtons.Jump))
                state.JumpBufferTicks = settings.JumpBufferTicks;

            if (state.JumpBufferTicks == 0)
                return false;

            if (!onGround && state.CoyoteTicks == 0)
            {
                state.JumpBufferTicks--;
                return false;
            }

            velocity.y = settings.JumpSpeed;
            state.JumpBufferTicks = 0;
            state.CoyoteTicks = 0;

            return true;
        }

        private Vector3 ComputeVelocity(
            Vector3 velocity,
            Vector3 wish,
            Vector3 groundNormal,
            bool onGround,
            bool jumped,
            float dt)
        {
            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            float acceleration = onGround ? settings.GroundAcceleration : settings.AirAcceleration;
            horizontal = Vector3.MoveTowards(horizontal, wish * settings.GroundSpeed, acceleration * dt);

            if (onGround && !jumped)
            {
                // Follow the slope at full horizontal speed.
                float speed = horizontal.magnitude;
                Vector3 along = Vector3.ProjectOnPlane(horizontal, groundNormal);

                return along.sqrMagnitude > MinSlopeSqrMagnitude ? along.normalized * speed : Vector3.zero;
            }

            float fallSpeed = Mathf.Max(velocity.y + settings.Gravity * dt, settings.MaxFallSpeed);

            return new Vector3(horizontal.x, fallSpeed, horizontal.z);
        }
    }
}
