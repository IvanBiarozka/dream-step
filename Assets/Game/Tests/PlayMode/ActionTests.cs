using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace DreamDuelArena.Tests
{
    /// <summary>Combat actions against the motor: attack phases, block effects and the permission gates.</summary>
    public sealed class ActionTests : MotorTestBase
    {
        private const float WallX = 3f;
        private const float WallHalfThickness = 0.2f;

        private static readonly Vector3 BesideWall = new Vector3(WallX - WallHalfThickness - 0.4f - 0.03f, 12f, 0f);

        [Test]
        public void AttackWalksThroughWindupActiveAndRecovery()
        {
            Run(1, 0f, 0f, InputButtons.Attack);
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.Windup));

            Run(settings.AttackWindupTicks, 0f, 0f);
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.Active));

            Run(settings.AttackActiveTicks, 0f, 0f);
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.Recovery));

            Run(settings.AttackRecoveryTicks, 0f, 0f);
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.None));
        }

        [Test]
        public void SecondSwingWaitsForTheInterval()
        {
            Run(1, 0f, 0f, InputButtons.Attack);
            Run(settings.AttackIntervalTicks - 2, 0f, 0f);

            Run(1, 0f, 0f, InputButtons.Attack);
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.Recovery), "still the first swing");

            Run(2, 0f, 0f);
            Run(1, 0f, 0f, InputButtons.Attack);
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.Windup));
        }

        [Test]
        public void HeldBlockStartsAndEndsWithTheKey()
        {
            Run(2, 0f, 0f, held: InputButtons.Block);
            Assert.That(actions.IsBlocking, Is.True);

            Run(1, 0f, 0f);
            Assert.That(actions.IsBlocking, Is.False);
        }

        [Test]
        public void BlockSlowsGroundRun()
        {
            Run(40, 0f, 1f, held: InputButtons.Block);

            float speed = new Vector2(state.Velocity.x, state.Velocity.z).magnitude;

            Assert.That(speed, Is.EqualTo(settings.GroundSpeed * settings.BlockSpeedFactor).Within(0.05f));
        }

        [Test]
        public void BlockInterruptsASlide()
        {
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(1, 0f, 1f, InputButtons.Slide);
            Assert.That(state.SlideTicksLeft, Is.GreaterThan(0));

            Run(2, 0f, 1f, held: InputButtons.Block);

            Assert.That(state.SlideTicksLeft, Is.EqualTo(0));
            Assert.That(actions.IsBlocking, Is.True);
        }

        [Test]
        public void SlideCannotStartWhileBlocking()
        {
            Run(5, 0f, 1f, held: InputButtons.Block);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);

            Run(1, 0f, 1f, InputButtons.Slide, held: InputButtons.Block);

            Assert.That(state.SlideTicksLeft, Is.EqualTo(0));
        }

        [Test]
        public void DashCannotStartWhileBlocking()
        {
            Run(2, 0f, 1f, held: InputButtons.Block);

            Run(1, 0f, 1f, InputButtons.Dash, held: InputButtons.Block);

            Assert.That(state.DashTicksLeft, Is.EqualTo(0));
        }

        [Test]
        public void DashCannotCancelASwing()
        {
            Run(1, 0f, 1f, InputButtons.Attack);

            Run(1, 0f, 1f, InputButtons.Dash);

            Assert.That(state.DashTicksLeft, Is.EqualTo(0));
            Assert.That(actions.AttackPhase, Is.Not.EqualTo(AttackPhase.None));
        }

        [Test]
        public void BlockCannotCancelASwing()
        {
            Run(1, 0f, 0f, InputButtons.Attack);

            Run(3, 0f, 0f, held: InputButtons.Block);

            Assert.That(actions.IsBlocking, Is.False);
            Assert.That(actions.AttackPhase, Is.Not.EqualTo(AttackPhase.None));
        }

        [Test]
        public void BlockStartsAfterTheSwingEndsWhenStillHeld()
        {
            Run(1, 0f, 0f, InputButtons.Attack);
            int swing = settings.AttackWindupTicks + settings.AttackActiveTicks + settings.AttackRecoveryTicks;

            Run(swing + 2, 0f, 0f, held: InputButtons.Block);

            Assert.That(actions.IsBlocking, Is.True);
        }

        [Test]
        public void AttackAndThrowAreNotAllowedDuringADash()
        {
            Run(1, 0f, 1f, InputButtons.Dash);
            Assert.That(state.DashTicksLeft, Is.GreaterThan(0));

            Run(1, 0f, 1f, InputButtons.Attack);

            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.None));
            Assert.That(ActionRules.CanStart(ActionKind.Throw, state, actions), Is.False);
        }

        [Test]
        public void ThrowWaitsUntilTheSwingHasLanded()
        {
            Run(1, 0f, 0f, InputButtons.Attack);
            Assert.That(ActionRules.CanStart(ActionKind.Throw, state, actions), Is.False, "windup");

            Run(settings.AttackWindupTicks, 0f, 0f);
            Assert.That(ActionRules.CanStart(ActionKind.Throw, state, actions), Is.False, "active");

            Run(settings.AttackActiveTicks, 0f, 0f);
            Assert.That(ActionRules.CanStart(ActionKind.Throw, state, actions), Is.True, "recovery");
        }

        [Test]
        public void AttackIsAllowedInTheAirOnASlideAndOnAWall()
        {
            Place(new Vector3(0f, 3f, 0f));
            Run(1, 0f, 0f, InputButtons.Attack);
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.Windup), "air");

            Place(Rest);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(1, 0f, 1f, InputButtons.Slide);
            Run(1, 0f, 1f, InputButtons.Attack);
            Assert.That(state.SlideTicksLeft, Is.GreaterThan(0));
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.Windup), "slide");

            GameObject wall = Box(new Vector3(WallX, 15f, 30f), new Vector3(WallHalfThickness * 2f, 30f, 64f));
            wall.AddComponent<WallRunSurfaceComponent>();
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(3, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.True);
            Run(1, 0f, 1f, InputButtons.Attack);
            Assert.That(actions.AttackPhase, Is.EqualTo(AttackPhase.Windup), "wall");
            Assert.That(state.IsWallRunning, Is.True, "a swing does not stop the run");
        }

        [Test]
        public void BlockCannotStartOnAWallAndDoesNotStopTheRun()
        {
            GameObject wall = Box(new Vector3(WallX, 15f, 30f), new Vector3(WallHalfThickness * 2f, 30f, 64f));
            wall.AddComponent<WallRunSurfaceComponent>();
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);
            Run(3, 0f, 1f);
            Assert.That(state.IsWallRunning, Is.True);

            Run(5, 0f, 1f, held: InputButtons.Block);

            Assert.That(actions.IsBlocking, Is.False);
            Assert.That(state.IsWallRunning, Is.True);
        }

        [Test]
        public void WallRunCannotBeEnteredWhileBlocking()
        {
            GameObject wall = Box(new Vector3(WallX, 15f, 30f), new Vector3(WallHalfThickness * 2f, 30f, 64f));
            wall.AddComponent<WallRunSurfaceComponent>();
            Place(BesideWall);
            state.Velocity = new Vector3(0f, 0f, settings.GroundSpeed);

            Run(10, 0f, 1f, held: InputButtons.Block);

            Assert.That(actions.IsBlocking, Is.True);
            Assert.That(state.IsWallRunning, Is.False);
        }

        [Test]
        public void SnapshotCarriesTheActionState()
        {
            Run(1, 0f, 0f, InputButtons.Attack, held: InputButtons.Block);
            PlayerSnapshot snapshot = new PlayerSnapshot(state, actions);

            GameObject go = new GameObject("Player");
            world.Add(go);
            PlayerActionComponent component = go.AddComponent<PlayerActionComponent>();
            component.Initialize(settings);
            component.Restore(snapshot);

            Assert.That(component.State.AttackPhase, Is.EqualTo(actions.AttackPhase));
            Assert.That(component.State.AttackPhaseTicksLeft, Is.EqualTo(actions.AttackPhaseTicksLeft));
            Assert.That(component.State.AttackCooldownTicks, Is.EqualTo(actions.AttackCooldownTicks));
            Assert.That(component.State.IsBlocking, Is.EqualTo(actions.IsBlocking));
        }
    }
}
