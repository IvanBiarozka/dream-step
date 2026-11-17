using System.Linq;
using System.Reflection;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests
{
    public sealed class ParkourTests : MotorTestBase
    {
        private const float WallX = 3f;
        private const float WallHalfThickness = 0.2f;

        // The capsule touches the wall on its right while facing +Z (yaw 0).
        private static readonly Vector3 BesideWall = new Vector3(WallX - WallHalfThickness - 0.4f - 0.03f, 12f, 0f);

        [Test]
        public void DashWithoutInputGoesForwardAndRechargesAfterOneHundredEightyTicks()
        {
            Run(1, 0f, 0f, InputButtons.Dash);
            Run(9, 0f, 0f);

            Assert.That(state.Position.z, Is.InRange(3.4f, 3.9f));
            Assert.That(state.DashTicksLeft, Is.EqualTo(0));
            Assert.That(state.DashCooldownTicks, Is.EqualTo(settings.DashRechargeTicks));

            Run(178, 0f, 0f);
            Run(1, 0f, 0f, InputButtons.Dash);
            Assert.That(state.DashTicksLeft, Is.EqualTo(0), "the charge is still recharging");

            Run(1, 0f, 0f, InputButtons.Dash);
            Assert.That(state.DashTicksLeft, Is.GreaterThan(0), "the charge is back after 180 ticks");
        }

        [Test]
        public void DashFollowsTheMovementInput()
        {
            Run(1, 1f, 0f, InputButtons.Dash);
            Run(9, 1f, 0f);

            Assert.That(state.Position.x, Is.InRange(3.4f, 3.9f));
            Assert.That(state.Position.z, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void DashInTheAirKeepsItsHeight()
        {
            Place(new Vector3(0f, 5f, 0f));
            Run(1, 0f, 0f, InputButtons.Dash);
            float startHeight = state.Position.y;

            Run(9, 0f, 0f);

            Assert.That(state.Position.y, Is.EqualTo(startHeight).Within(0.01f));
            Assert.That(state.Position.z, Is.GreaterThan(3f));
        }

        [Test]
        public void DashStopsAtAThinWallAndStartsRecharging()
        {
            Box(new Vector3(0f, 1.5f, 2f), new Vector3(6f, 3f, 0.05f));

            Run(1, 0f, 0f, InputButtons.Dash);
            Run(15, 0f, 0f);

            Assert.That(state.Position.z, Is.LessThan(2f - 0.025f - settings.Radius + 0.01f));
            Assert.That(state.Position.z, Is.GreaterThan(1.3f));
            Assert.That(state.DashTicksLeft, Is.EqualTo(0));
            Assert.That(state.DashCooldownTicks, Is.GreaterThan(0));
        }

        [Test]
        public void DashCannotStartDuringAWallRun()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(20, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.True);

            Run(1, 0f, 1f, InputButtons.Dash);

            Assert.That(state.DashTicksLeft, Is.EqualTo(0));
            Assert.That(state.DashCooldownTicks, Is.EqualTo(0), "the charge is not spent");
            Assert.That(state.IsWallRunning, Is.True);
        }

        [Test]
        public void DashGrantsNoInvulnerability()
        {
            string[] names = typeof(PlayerMoveState).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Select(field => field.Name)
                .ToArray();

            Assert.That(names.Any(name => name.Contains("Invulnerab") || name.Contains("Immune")), Is.False);
        }

        [Test]
        public void SlideLastsAboutEightTenthsOfASecondAndSlowsDown()
        {
            Run(30, 0f, 1f);
            float runSpeed = HorizontalSpeed();

            Run(1, 0f, 1f, InputButtons.Slide);
            Assert.That(state.IsLow, Is.True);
            Assert.That(state.SlideTicksLeft, Is.EqualTo(settings.SlideTicks));

            Run(23, 0f, 1f);
            Assert.That(HorizontalSpeed(), Is.LessThan(runSpeed));

            Run(25, 0f, 1f);
            Assert.That(state.SlideTicksLeft, Is.EqualTo(0));
            Assert.That(state.IsLow, Is.False, "there is room to stand");
            Assert.That(state.SlideCooldownTicks, Is.GreaterThan(0));
        }

        [Test]
        public void SlideNeedsGroundSpeed()
        {
            Run(1, 0f, 0f, InputButtons.Slide);

            Assert.That(state.IsLow, Is.False);
            Assert.That(state.SlideTicksLeft, Is.EqualTo(0));
        }

        [Test]
        public void RepeatedSlidePressesNeverBuildSpeed()
        {
            float fastest = 0f;

            for (int i = 0; i < 200; i++)
            {
                Run(1, 0f, 1f, InputButtons.Slide);
                fastest = Mathf.Max(fastest, HorizontalSpeed());
            }

            Assert.That(fastest, Is.LessThanOrEqualTo(settings.GroundSpeed + 0.01f));
        }

        [Test]
        public void PlayerCannotStandUpUnderALowCeiling()
        {
            Box(new Vector3(0f, 1.4f, 6f), new Vector3(4f, 0.4f, 8f));
            Place(new Vector3(0f, 0.03f, 1f));
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);

            Run(1, 0f, 1f, InputButtons.Slide);
            Run(59, 0f, 0f);

            Assert.That(state.SlideTicksLeft, Is.EqualTo(0));
            Assert.That(state.Position.z, Is.InRange(2f, 10f));
            Assert.That(state.IsLow, Is.True, "the standing capsule does not fit under the ceiling");

            Run(240, 0f, 1f);

            Assert.That(state.Position.z, Is.GreaterThan(10f));
            Assert.That(state.IsLow, Is.False, "the player stands up after leaving the low space");
        }

        [Test]
        public void WallRunHasNoTimeLimit()
        {
            Wall(-2f, 42f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);

            Run(180, 0f, 1f);

            Assert.That(state.IsWallRunning, Is.True);
            Assert.That(state.Position.z, Is.GreaterThan(20f));
        }

        [Test]
        public void WallRunKeepsTheEntryHeightAndSpeed()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 6f, settings.GroundSpeed);

            Run(2, 0f, 1f);
            float height = state.Position.y;
            float speed = HorizontalSpeed();

            Run(240, 0f, 1f);

            Assert.That(state.IsWallRunning, Is.True);
            Assert.That(state.Position.y, Is.EqualTo(height).Within(0.01f), "no climbing and no sinking");
            Assert.That(HorizontalSpeed(), Is.EqualTo(speed).Within(0.05f));
            Assert.That(state.Position.z, Is.GreaterThan(25f));
        }

        [Test]
        public void WallRunKeepsTheSpeedTheWallWasTouchedWith()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, 11f);

            Run(120, 0f, 1f);

            Assert.That(state.IsWallRunning, Is.True);
            Assert.That(HorizontalSpeed(), Is.EqualTo(11f).Within(0.05f), "boosted entry speed is kept");
        }

        [Test]
        public void StandingJumpOntoTheWallRunsAtTheMinimumSpeedBelowNormalSpeed()
        {
            Wall(-2f, 62f);
            Place(new Vector3(WallX - WallHalfThickness - settings.Radius - settings.SkinWidth, 0.03f, 0f));

            Run(1, 0f, 1f, InputButtons.Jump);
            Run(10, 0f, 1f);

            Assert.That(state.IsWallRunning, Is.True);
            Assert.That(HorizontalSpeed(), Is.EqualTo(settings.WallRunMinSpeed).Within(0.1f));
            Assert.That(settings.WallRunMinSpeed, Is.LessThan(settings.GroundSpeed));
            Assert.That(state.Velocity.z, Is.GreaterThan(0f), "runs forward, where the player faces");
        }

        [Test]
        public void WallBounceAddsSpeedAlongTheWall()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(20, 0f, 1f);

            Run(1, 0f, 1f, InputButtons.Jump);

            Assert.That(state.Velocity.z, Is.GreaterThan(settings.GroundSpeed + settings.WallJumpSpeedBonus - 0.5f));
        }

        [Test]
        public void WallBounceSpeedBonusIsCapped()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.WallJumpSpeedCap);
            Run(20, 0f, 1f);

            Run(1, 0f, 1f, InputButtons.Jump);

            Assert.That(state.Velocity.z, Is.LessThanOrEqualTo(settings.WallJumpSpeedCap + 0.05f));
            Assert.That(state.Velocity.z, Is.GreaterThan(settings.WallJumpSpeedCap - 0.5f), "no loss either");
        }

        [Test]
        public void SpeedAboveNormalFadesSlowlyInTheAir()
        {
            Place(new Vector3(0f, 8f, 0f));
            state.Velocity = new Vector3(0f, 0f, 12f);

            Run(30, 0f, 1f);

            Assert.That(HorizontalSpeed(), Is.GreaterThan(12f - settings.AirExcessSpeedDrag * 0.5f - 0.2f));
            Assert.That(HorizontalSpeed(), Is.LessThan(12f));
        }

        [Test]
        public void ViewTurnsOnlyTwentyDegreesTowardTheWall()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(2, 0f, 1f);

            Run(10, 0f, 1f, lookX: 15f);

            Assert.That(state.IsWallRunning, Is.True);
            Assert.That(state.Yaw, Is.EqualTo(settings.WallRunLookTowardWallDegrees).Within(0.01f));
        }

        [Test]
        public void ViewTurnsOnlySeventyDegreesAwayFromTheWall()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(2, 0f, 1f);

            Run(10, 0f, 1f, lookX: -20f);

            Assert.That(state.IsWallRunning, Is.True);
            Assert.That(state.Yaw, Is.EqualTo(-settings.WallRunLookAwayDegrees).Within(0.01f));
        }

        [Test]
        public void ViewLimitsAreMirroredForAWallOnTheLeft()
        {
            GameObject wall = Box(new Vector3(-WallX, 15f, 30f), new Vector3(WallHalfThickness * 2f, 30f, 64f));
            wall.AddComponent<WallRunSurfaceComponent>();
            Place(new Vector3(-BesideWall.x, BesideWall.y, 0f));
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(2, 0f, 1f);

            Run(10, 0f, 1f, lookX: 20f);
            Assert.That(state.Yaw, Is.EqualTo(settings.WallRunLookAwayDegrees).Within(0.01f));

            Run(20, 0f, 1f, lookX: -20f);
            Assert.That(state.Yaw, Is.EqualTo(-settings.WallRunLookTowardWallDegrees).Within(0.01f));
            Assert.That(state.IsWallRunning, Is.True);
        }

        [Test]
        public void ViewIsBroughtBackGraduallyWhenItStartsOutsideTheRange()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Yaw = 90f;
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(1, 0f, 1f);

            Run(3, 0f, 1f);
            Assert.That(state.Yaw, Is.GreaterThan(settings.WallRunLookTowardWallDegrees + 1f));

            Run(30, 0f, 1f);
            Assert.That(state.Yaw, Is.EqualTo(settings.WallRunLookTowardWallDegrees).Within(0.01f));
        }

        [Test]
        public void ViewPitchIsLimitedDuringAWallRun()
        {
            Wall(-2f, 62f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(2, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.True);

            Run(10, 0f, 1f, lookY: 20f);
            Assert.That(state.Pitch, Is.EqualTo(settings.WallRunLookPitchDegrees).Within(0.01f));

            Run(10, 0f, 1f, lookY: -20f);
            Assert.That(state.Pitch, Is.EqualTo(-settings.WallRunLookPitchDegrees).Within(0.01f));
        }

        [Test]
        public void ViewIsFreeOutsideAWallRun()
        {
            Run(5, 0f, 0f, lookX: 100f);

            Assert.That(state.Yaw, Is.EqualTo(500f).Within(0.01f));
        }

        [Test]
        public void UnmarkedWallCannotBeRunAlongOrBouncedOff()
        {
            Box(new Vector3(WallX, 15f, 30f), new Vector3(WallHalfThickness * 2f, 30f, 64f));
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);

            Run(10, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.False);

            Run(1, 0f, 1f, InputButtons.Jump);
            Assert.That(state.Velocity.x, Is.GreaterThan(-settings.WallJumpAwaySpeed + 1f), "no bounce");
        }

        [Test]
        public void WallRunEndsWhereTheWallEnds()
        {
            Wall(-2f, 10f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);

            Run(30, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.True);

            Run(60, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.False);
            Assert.That(state.Position.z, Is.GreaterThan(10f));
        }

        [Test]
        public void WallRunEndsWhenForwardInputIsReleased()
        {
            Wall(-2f, 42f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);

            Run(20, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.True);

            Run(2, 0f, 0f);

            Assert.That(state.IsWallRunning, Is.False);
        }

        [Test]
        public void JumpDuringWallRunBouncesOffAndLocksTheWall()
        {
            Wall(-2f, 42f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(20, 0f, 1f);

            Run(1, 0f, 1f, InputButtons.Jump);

            Assert.That(state.IsWallRunning, Is.False);
            Assert.That(state.IsWallLockout, Is.True);
            Assert.That(state.Velocity.x, Is.LessThan(-settings.WallJumpAwaySpeed + 1f), "pushed away from the wall");
            Assert.That(state.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void WallRunCannotBeReenteredWhileStillTouchingTheWall()
        {
            Wall(-2f, 42f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            state.IsWallLockout = true;

            Run(5, 0f, 1f);

            Assert.That(state.IsWallRunning, Is.False);
            Assert.That(state.IsWallLockout, Is.True);
        }

        [Test]
        public void WallRunCanBeReenteredAfterSeparatingFromTheWall()
        {
            Wall(-2f, 42f);
            Place(new Vector3(0f, 12f, 0f));
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            state.IsWallLockout = true;

            Run(1, 0f, 1f);
            Assert.That(state.IsWallLockout, Is.False, "a tick without wall contact clears the lockout");

            state.Position = BesideWall;
            Run(1, 0f, 1f);

            Assert.That(state.IsWallRunning, Is.True);
        }

        [Test]
        public void JumpBouncesOffAWallWithoutRunning()
        {
            Wall(-2f, 42f);
            Place(BesideWall);

            Run(1, 0f, 0f, InputButtons.Jump);

            Assert.That(state.Velocity.x, Is.LessThan(0f));
            Assert.That(state.Velocity.y, Is.GreaterThan(0f));
            Assert.That(state.IsWallLockout, Is.True);
        }

        [Test]
        public void ParkourStateReplaysIdenticallyFromASnapshot()
        {
            Wall(-2f, 42f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(20, 0f, 1f);
            PlayerMoveState saved = state;
            uint savedTick = tick;
            Run(1, 0f, 1f, InputButtons.Jump);
            Run(1, 0f, 1f, InputButtons.Dash);
            Run(40, 1f, 1f);
            PlayerMoveState expected = state;

            state = saved;
            tick = savedTick;
            Run(1, 0f, 1f, InputButtons.Jump);
            Run(1, 0f, 1f, InputButtons.Dash);
            Run(40, 1f, 1f);

            Assert.AreEqual(expected.Position, state.Position);
            Assert.AreEqual(expected.Velocity, state.Velocity);
            Assert.AreEqual(expected.DashDirection, state.DashDirection);
            Assert.AreEqual(expected.DashTicksLeft, state.DashTicksLeft);
            Assert.AreEqual(expected.DashCooldownTicks, state.DashCooldownTicks);
            Assert.AreEqual(expected.IsWallRunning, state.IsWallRunning);
            Assert.AreEqual(expected.IsWallLockout, state.IsWallLockout);
            Assert.AreEqual(expected.WallNormal, state.WallNormal);
        }

        [Test]
        public void WallRunBounceDashAndSlideChainIntoOneRoute()
        {
            Wall(-2f, 42f);
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            bool wasSliding = false;

            Run(20, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.True);

            Run(1, 0f, 1f, InputButtons.Jump);
            Run(1, 0f, 1f, InputButtons.Dash);
            Run(10, 0f, 1f);
            Assert.That(state.DashCooldownTicks, Is.GreaterThan(0), "the dash was spent");

            for (int i = 0; i < 400 && !state.Grounded; i++)
                Run(1, 0f, 1f);

            Assert.That(state.Grounded, Is.True, "the player lands");
            Assert.That(HorizontalSpeed(), Is.GreaterThanOrEqualTo(settings.SlideMinSpeed));

            Run(1, 0f, 1f, InputButtons.Slide);
            wasSliding = state.IsLow;

            Assert.That(wasSliding, Is.True, "the route ends in a slide");
        }

        private float HorizontalSpeed() => new Vector2(state.Velocity.x, state.Velocity.z).magnitude;

        /// <summary>A tall wall along Z whose left face is at WallX, from z = start to z = end.</summary>
        private void Wall(float start, float end)
        {
            GameObject wall = Box(
                new Vector3(WallX, 15f, (start + end) * 0.5f),
                new Vector3(WallHalfThickness * 2f, 30f, end - start));
            wall.AddComponent<WallRunSurfaceComponent>();
        }
    }
}
