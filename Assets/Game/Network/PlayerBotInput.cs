using System;
using UnityEngine;
using DreamDuelArena.Gameplay.Player;

namespace DreamDuelArena.Network
{
    /// <summary>
    /// Scripted input for unattended prediction runs. Even owner ids strafe in a circle (every button
    /// in turn); odd owner ids hug the wall, run along it and bounce off, which exercises wall run and bounce.
    /// </summary>
    public static class PlayerBotInput
    {
        private const float CirclePhasePerTick = 0.02f;
        private const float CircleLookCounts = 5f;
        private const uint JumpPeriodTicks = 120;
        private const uint JumpOffsetTicks = 30;
        private const uint DashPeriodTicks = 200;
        private const uint DashOffsetTicks = 100;
        private const uint SlidePeriodTicks = 170;
        private const uint SlideOffsetTicks = 60;
        private const uint AttackPeriodTicks = 90;
        private const uint AttackOffsetTicks = 10;
        private const uint BlockPeriodTicks = 300;
        private const uint BlockHeldTicks = 40;
        private const uint BlockOffsetTicks = 200;
        private const uint WallEnterJumpTick = 20; // jump onto the wall, then run along it
        private const uint WallBounceTick = 150; // jump during the run: a wall bounce
        private const float WallPressure = 0.3f;
        private const uint WallLegTicks = 200;
        private const uint HostileFromTick = 600;
        private const uint DuelSwingPeriodTicks = 40;
        private const uint DuelFirstSwingOffset = 10;
        private const uint DuelSecondSwingOffset = 30;
        private const uint DuelBlockUntilTick = 400;
        private const float StrafeHalfWidth = 1.5f;
        private const uint StrafeSwingChance = 20; // one tick in 20 on average
        private const uint StrafeThrowChance = 60;

        // In the swing recovery of the first bot: two land on the raised block, the last one on an open target.
        private static readonly uint[] DuelThrowTicks = { 150, 270, 510 };
        private const float TurnAroundLookCounts = 1800f; // 180 degrees at the look scale

        private static float strafeSide = 1f;

        /// <summary>
        /// Duel bots face each other: owner 0 swings and throws shurikens, owner 1 blocks first and then swings back.
        /// </summary>
        public static bool IsDuel { get; set; }

        /// <summary>
        /// Duel variant for lag measurements: the second bot strafes left and right with its block up, so swings and
        /// shurikens meet a moving target and nobody dies.
        /// </summary>
        public static bool IsStrafe { get; set; }

        /// <summary>A hostile bot sends NaN movement after a while: the server must reject it and drop it.</summary>
        public static bool IsHostile { get; set; }

        /// <summary>After Stop the bots send empty input, so a run can check that the state settles.</summary>
        public static bool IsStopped { get; private set; }

        public static void Stop() => IsStopped = true;

        /// <param name="position">Where the bot stands now; only the strafer steers by it (and by its yaw).</param>
        public static PlayerInputFrame Build(uint tick, int ownerId, Vector3 position, float yaw)
        {
            if (IsStopped)
                return new PlayerInputFrame(tick, 1, tick, 0f, 0f, 0f, 0f, 0, 0, 0);

            if (IsHostile && tick > HostileFromTick)
                return new PlayerInputFrame(tick, 1, tick, float.NaN, 1f, 0f, 0f, 0, 0, 0);

            if (IsDuel)
                return Duel(tick, ownerId, position, yaw);

            return ownerId % 2 == 0 ? Circle(tick) : WallHop(tick);
        }

        private static PlayerInputFrame Duel(uint tick, int ownerId, Vector3 position, float yaw)
        {
            bool isFirst = ownerId % 2 == 0;

            if (IsStrafe)
                return isFirst ? StrafeAttacker(tick) : Strafer(tick, position, yaw);

            bool isBlocking = !isFirst && tick < DuelBlockUntilTick;
            uint offset = isFirst ? DuelFirstSwingOffset : DuelSecondSwingOffset;
            bool isSwinging = !isBlocking && tick % DuelSwingPeriodTicks == offset;
            InputButtons pressed = isSwinging ? InputButtons.Attack : InputButtons.None;

            if (isFirst && Array.IndexOf(DuelThrowTicks, tick) >= 0)
                pressed |= InputButtons.Throw;

            return new PlayerInputFrame(
                tick,
                1,
                tick,
                0f,
                0f,
                0f,
                0f,
                isBlocking ? InputButtons.Block : InputButtons.None,
                pressed,
                InputButtons.None);
        }

        /// <summary>
        /// Swings and throws on scattered ticks: at a fixed period they would always meet the strafer at the same
        /// point of its run, and the measurement would show the phase, not the lag.
        /// </summary>
        private static PlayerInputFrame StrafeAttacker(uint tick)
        {
            InputButtons pressed = InputButtons.None;
            uint scattered = Scatter(tick);

            if (scattered % StrafeSwingChance == 0)
                pressed |= InputButtons.Attack;

            if (scattered % StrafeThrowChance == 1)
                pressed |= InputButtons.Throw;

            return new PlayerInputFrame(tick, 1, tick, 0f, 0f, 0f, 0f, InputButtons.None, pressed, InputButtons.None);
        }

        private static uint Scatter(uint tick)
        {
            uint hash = unchecked(tick * 2654435761u);

            return hash ^ (hash >> 15);
        }

        /// <summary>
        /// Runs across the attacker's line (x = 0, the duel spots) and turns beyond StrafeHalfWidth on either side,
        /// so it keeps crossing the reach of the sword whatever tick it started on.
        /// </summary>
        private static PlayerInputFrame Strafer(uint tick, Vector3 position, float yaw)
        {
            if (position.x > StrafeHalfWidth)
                strafeSide = -1f;
            else if (position.x < -StrafeHalfWidth)
                strafeSide = 1f;

            // strafeSide is along world x; the move axis is along the bot's own right, which turns with its yaw.
            float rightAlongX = Mathf.Cos(yaw * Mathf.Deg2Rad);
            float moveX = rightAlongX >= 0f ? strafeSide : -strafeSide;

            return new PlayerInputFrame(tick, 1, tick, moveX, 0f, 0f, 0f, InputButtons.Block, 0, 0);
        }

        private static PlayerInputFrame Circle(uint tick)
        {
            float phase = tick * CirclePhasePerTick;
            InputButtons pressed = InputButtons.None;
            InputButtons held = InputButtons.None;

            if (tick % JumpPeriodTicks == JumpOffsetTicks)
                pressed |= InputButtons.Jump;

            if (tick % DashPeriodTicks == DashOffsetTicks)
                pressed |= InputButtons.Dash;

            if (tick % SlidePeriodTicks == SlideOffsetTicks)
                pressed |= InputButtons.Slide;

            if (tick % AttackPeriodTicks == AttackOffsetTicks)
                pressed |= InputButtons.Attack;

            if ((tick + BlockPeriodTicks - BlockOffsetTicks) % BlockPeriodTicks < BlockHeldTicks)
                held |= InputButtons.Block;

            return new PlayerInputFrame(
                tick,
                1,
                tick,
                Mathf.Sin(phase),
                Mathf.Cos(phase),
                CircleLookCounts,
                0f,
                held,
                pressed,
                InputButtons.None);
        }

        // Runs one leg along the wall with one bounce, turns around and runs back, so the bot never leaves the arena.
        private static PlayerInputFrame WallHop(uint tick)
        {
            uint leg = tick / WallLegTicks;
            bool isTurning = tick % WallLegTicks == 0 && leg > 0;
            uint legTick = tick % WallLegTicks;
            bool isJumping = legTick == WallEnterJumpTick || legTick == WallBounceTick;
            InputButtons pressed = isJumping ? InputButtons.Jump : InputButtons.None;

            // The wall is on the right going one way and on the left coming back.
            float pressure = leg % 2 == 0 ? WallPressure : -WallPressure;

            return new PlayerInputFrame(
                tick,
                1,
                tick,
                pressure,
                1f,
                isTurning ? TurnAroundLookCounts : 0f,
                0f,
                InputButtons.None,
                pressed,
                InputButtons.None);
        }
    }
}
