using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Slide: a low capsule and no steering for about 0.8 s. A press needs ground speed and a finished cooldown,
    /// holding the key never restarts it, and the player stays low until the standing capsule fits.
    /// </summary>
    public sealed class SlideSystem
    {
        private readonly MotorSettings settings;
        private readonly KinematicMotor motor;

        public SlideSystem(MotorSettings settings, KinematicMotor motor)
        {
            this.settings = settings;
            this.motor = motor;
        }

        public void TickCooldown(ref PlayerMoveState state)
        {
            if (state.SlideCooldownTicks > 0)
                state.SlideCooldownTicks--;
        }

        /// <summary>Starts, advances or ends the slide, then stands up when there is room.</summary>
        public void Evaluate(
            ref PlayerMoveState state,
            in PlayerInputFrame input,
            bool isAllowed,
            bool onGround,
            Vector3 velocity)
        {
            if (state.SlideTicksLeft > 0)
                Advance(ref state, input, onGround);
            else if (isAllowed && CanStart(state, input, onGround, velocity))
                Start(ref state);

            if (state.IsLow && state.SlideTicksLeft == 0 && motor.CanStandUp(state.Position))
                state.IsLow = false;
        }

        public void Cancel(ref PlayerMoveState state)
        {
            if (state.SlideTicksLeft == 0)
                return;

            state.SlideTicksLeft = 0;
            state.SlideCooldownTicks = settings.SlideCooldownTicks;
        }

        private void Advance(ref PlayerMoveState state, in PlayerInputFrame input, bool onGround)
        {
            if (!onGround || input.WasPressed(InputButtons.Jump))
            {
                Cancel(ref state);
                return;
            }

            state.SlideTicksLeft--;

            if (state.SlideTicksLeft == 0)
                state.SlideCooldownTicks = settings.SlideCooldownTicks;
        }

        private bool CanStart(in PlayerMoveState state, in PlayerInputFrame input, bool onGround, Vector3 velocity)
        {
            if (!onGround || state.IsLow || state.SlideCooldownTicks > 0 || !input.WasPressed(InputButtons.Slide))
                return false;

            float speed = new Vector2(velocity.x, velocity.z).magnitude;

            return speed >= settings.SlideMinSpeed;
        }

        private void Start(ref PlayerMoveState state)
        {
            state.SlideTicksLeft = settings.SlideTicks;
            state.IsLow = true;
        }
    }
}
