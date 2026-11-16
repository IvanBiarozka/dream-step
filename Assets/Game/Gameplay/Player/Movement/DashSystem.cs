using UnityEngine;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Horizontal dash with one charge. It never grants invulnerability. Direction is fixed at the start:
    /// the movement input, or forward without input.
    /// </summary>
    public sealed class DashSystem
    {
        private const float MinDirectionSqrMagnitude = 1e-4f;

        private readonly MotorSettings settings;

        public DashSystem(MotorSettings settings)
        {
            this.settings = settings;
        }

        public void TickCooldown(ref PlayerMoveState state)
        {
            if (state.DashCooldownTicks > 0)
                state.DashCooldownTicks--;
        }

        public bool TryStart(ref PlayerMoveState state, in PlayerInputFrame input, Vector3 wish)
        {
            bool isReady = state.DashTicksLeft == 0 && state.DashCooldownTicks == 0;

            if (!input.WasPressed(InputButtons.Dash) || !isReady)
                return false;

            state.DashDirection = wish.sqrMagnitude > MinDirectionSqrMagnitude ? wish.normalized : Forward(state.Yaw);
            state.DashTicksLeft = settings.DashTicks;

            return true;
        }

        public Vector3 Velocity(in PlayerMoveState state) => state.DashDirection * settings.DashSpeed;

        /// <summary>The dash stops early when an obstacle swallows more than the configured share.</summary>
        public bool IsBlocked(Vector3 from, Vector3 to, Vector3 wantedDelta)
        {
            Vector3 moved = to - from;
            float actual = new Vector2(moved.x, moved.z).magnitude;
            float wanted = new Vector2(wantedDelta.x, wantedDelta.z).magnitude;

            return actual < wanted * settings.DashBlockedFraction;
        }

        /// <summary>Counts one tick down; the recharge starts when the dash ends, by time or by an obstacle.</summary>
        public void Advance(ref PlayerMoveState state, bool isBlocked)
        {
            state.DashTicksLeft--;

            if (isBlocked)
                state.DashTicksLeft = 0;

            if (state.DashTicksLeft == 0)
                state.DashCooldownTicks = settings.DashRechargeTicks;
        }

        /// <summary>After a dash the player keeps running along its direction at normal ground speed.</summary>
        public Vector3 ExitVelocity(in PlayerMoveState state) => state.DashDirection * settings.GroundSpeed;

        private static Vector3 Forward(float yaw)
        {
            float radians = yaw * Mathf.Deg2Rad;

            return new Vector3(Mathf.Sin(radians), 0f, Mathf.Cos(radians));
        }
    }
}
