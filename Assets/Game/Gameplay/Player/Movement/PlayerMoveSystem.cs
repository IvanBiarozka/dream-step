using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// The only writer of PlayerMoveState. Pure function of (state, input, tick, world):
    /// replays reproduce it exactly. Dash, slide and wall run are helpers it calls in a fixed order.
    /// </summary>
    public sealed class PlayerMoveSystem
    {
        private const float GroundProbe = 0.05f;
        private const float MaxPitch = 89f;
        private const float MaxWishSqrMagnitude = 1f; // diagonal input must not be faster than straight input
        private const float MinSlopeSqrMagnitude = 1e-8f;
        private const float MinScalableSpeed = 1e-4f;

        private readonly MotorSettings settings;
        private readonly KinematicMotor motor;
        private readonly DashSystem dash;
        private readonly SlideSystem slide;
        private readonly WallRunSystem wallRun;

        public PlayerMoveSystem(MotorSettings settings, PhysicsScene scene)
        {
            this.settings = settings;
            motor = new KinematicMotor(settings, scene);
            dash = new DashSystem(settings);
            slide = new SlideSystem(settings, motor);
            wallRun = new WallRunSystem(settings, motor);
        }

        public void Step(ref PlayerMoveState state, in PlayerInputFrame input, in TickContext tick) =>
            Step(ref state, input, tick, default);

        public void Step(
            ref PlayerMoveState state,
            in PlayerInputFrame input,
            in TickContext tick,
            in PlayerActionState actions)
        {
            float dt = tick.DeltaTime;

            state.Yaw += state.IsWallRunning
                ? wallRun.ConstrainYawDelta(state, input.LookDeltaX, dt)
                : input.LookDeltaX;
            state.Pitch = state.IsWallRunning
                ? wallRun.ConstrainPitch(state.Pitch, input.LookDeltaY, dt)
                : Mathf.Clamp(state.Pitch + input.LookDeltaY, -MaxPitch, MaxPitch);

            dash.TickCooldown(ref state);
            slide.TickCooldown(ref state);
            motor.CapsuleHeight = CurrentHeight(state);

            Vector3 wish = ComputeWish(state.Yaw, input);

            // A dash cannot start on a wall: the wall run has to end first.
            bool canDash = ActionRules.CanStart(ActionKind.Dash, state, actions);

            if (canDash && dash.TryStart(ref state, input, wish))
            {
                slide.Cancel(ref state);
                wallRun.Cancel(ref state);
            }

            if (state.DashTicksLeft > 0)
                StepDash(ref state, dt);
            else
                StepLocomotion(ref state, input, actions, wish, dt);
        }

        private float CurrentHeight(in PlayerMoveState state) => state.IsLow ? settings.SlideHeight : settings.Height;

        private void StepDash(ref PlayerMoveState state, float dt)
        {
            Vector3 velocity = dash.Velocity(state);
            Vector3 position = state.Position;
            Vector3 delta = velocity * dt;

            motor.Slide(ref position, ref velocity, delta);
            dash.Advance(ref state, dash.IsBlocked(state.Position, position, delta));

            if (state.DashTicksLeft == 0)
                velocity = dash.ExitVelocity(state);

            Finish(ref state, position, velocity, false, false);
        }

        private void StepLocomotion(
            ref PlayerMoveState state,
            in PlayerInputFrame input,
            in PlayerActionState actions,
            Vector3 wish,
            float dt)
        {
            bool onGround = motor.ProbeGround(state.Position, GroundProbe, out RaycastHit ground);
            Vector3 velocity = state.Velocity;

            // A block interrupts a slide; the player stays low until it can stand, which is a slow move.
            bool canSlide = ActionRules.CanStart(ActionKind.Slide, state, actions);

            if (!canSlide)
                slide.Cancel(ref state);

            slide.Evaluate(ref state, input, canSlide, onGround, velocity);
            motor.CapsuleHeight = CurrentHeight(state);

            WallContact contact = onGround ? WallContact.None : wallRun.Probe(state);
            bool canWallRun = ActionRules.CanStart(ActionKind.WallRun, state, actions);
            wallRun.Evaluate(ref state, contact, input, canWallRun, onGround, velocity);

            bool jumped = HandleJump(ref state, input, onGround, contact, ref velocity);
            Vector3 groundNormal = onGround ? ground.normal : Vector3.up;
            velocity = ComputeVelocity(state, actions, velocity, wish, groundNormal, onGround, jumped, dt);

            // A grounded tick that did not jump may climb steps and snap down to ramps.
            bool canStep = onGround && !jumped;
            Vector3 position = state.Position;
            Vector3 delta = velocity * dt;

            if (canStep)
                motor.SlideWithStep(ref position, ref velocity, delta);
            else
                motor.Slide(ref position, ref velocity, delta);

            Finish(ref state, position, velocity, canStep, jumped);
        }

        /// <summary>Writes the tick result: ground contact, snapping to ramps and the coyote timer.</summary>
        private void Finish(ref PlayerMoveState state, Vector3 position, Vector3 velocity, bool canSnap, bool jumped)
        {
            bool grounded = motor.ProbeGround(position, GroundProbe, out RaycastHit ground);

            if (!grounded && canSnap && motor.ProbeGround(position, settings.StepHeight, out ground))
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

        /// <summary>
        /// Buffers a jump press and spends it: on the ground first, then as a wall bounce when a wall is touched,
        /// then inside the coyote window.
        /// </summary>
        private bool HandleJump(
            ref PlayerMoveState state,
            in PlayerInputFrame input,
            bool onGround,
            in WallContact contact,
            ref Vector3 velocity)
        {
            if (input.WasPressed(InputButtons.Jump))
                state.JumpBufferTicks = settings.JumpBufferTicks;

            if (state.JumpBufferTicks == 0)
                return false;

            bool canWallBounce = !onGround && contact.Found;

            if (!onGround && !canWallBounce && state.CoyoteTicks == 0)
            {
                state.JumpBufferTicks--;
                return false;
            }

            if (canWallBounce)
                wallRun.Bounce(ref state, contact, ref velocity);
            else
                velocity.y = settings.JumpSpeed;

            state.JumpBufferTicks = 0;
            state.CoyoteTicks = 0;

            return true;
        }

        /// <summary>
        /// In the air a speed above GroundSpeed (from a wall bounce, for example) only fades slowly,
        /// so it survives until the next wall; steering still changes the direction freely.
        /// </summary>
        private Vector3 KeepExcessSpeed(Vector3 before, Vector3 after, float dt)
        {
            float beforeSpeed = before.magnitude;
            float afterSpeed = after.magnitude;

            if (beforeSpeed <= settings.GroundSpeed || afterSpeed < MinScalableSpeed)
                return after;

            float floor = Mathf.Max(settings.GroundSpeed, beforeSpeed - settings.AirExcessSpeedDrag * dt);

            return afterSpeed < floor ? after * (floor / afterSpeed) : after;
        }

        private Vector3 ComputeVelocity(
            in PlayerMoveState state,
            in PlayerActionState actions,
            Vector3 velocity,
            Vector3 wish,
            Vector3 groundNormal,
            bool onGround,
            bool jumped,
            float dt)
        {
            if (state.IsWallRunning)
                return wallRun.RunVelocity(state);

            Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
            Vector3 target = wish * settings.GroundSpeed;

            // Raising a block on the ground slows the run; in the air momentum is kept.
            if (onGround && actions.IsBlocking)
                target *= settings.BlockSpeedFactor;
            float acceleration = onGround ? settings.GroundAcceleration : settings.AirAcceleration;

            if (onGround && state.SlideTicksLeft > 0)
            {
                target = Vector3.zero;
                acceleration = settings.SlideDeceleration;
            }
            else if (state.IsLow)
            {
                target *= settings.CrouchSpeedFactor;
            }

            Vector3 steered = Vector3.MoveTowards(horizontal, target, acceleration * dt);
            horizontal = onGround ? steered : KeepExcessSpeed(horizontal, steered, dt);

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
