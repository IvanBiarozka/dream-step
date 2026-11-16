using System;
using System.Collections.Generic;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamDuelArena.Tests
{
    // Drives PlayerMoveSystem directly on a physics scene built from primitives; no frames or network involved.
    public sealed class MotorTests
    {
        private const float Dt = 1f / 60f;

        private static readonly Vector3 Rest = new Vector3(0f, 0.03f, 0f); // resting pose: SkinWidth above the floor

        private readonly List<GameObject> world = new List<GameObject>();
        private MotorSettings settings;
        private PlayerMoveSystem system;
        private PlayerMoveState state;
        private uint tick;

        [SetUp]
        public void SetUp()
        {
            settings = new MotorSettings();
            Box(new Vector3(0f, -0.5f, 0f), new Vector3(100f, 1f, 100f));
            Place(Rest);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in world)
                UnityEngine.Object.DestroyImmediate(go);

            world.Clear();
        }

        [Test]
        public void FallsAndRestsOnTheGround()
        {
            Place(new Vector3(0f, 3f, 0f));

            Run(120, 0f, 0f);

            Assert.IsTrue(state.Grounded);
            Assert.That(state.Position.y, Is.EqualTo(settings.SkinWidth).Within(0.02f));
            Assert.That(state.Velocity.y, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void DistancePerSecondDoesNotDependOnTickRate()
        {
            Run(120, 0f, 1f);
            float at60 = state.Position.z;
            Place(Rest);

            Run(240, 0f, 1f, dt: 1f / 120f);

            Assert.That(state.Position.z, Is.EqualTo(at60).Within(0.1f));
        }

        [Test]
        public void ThinWallStopsTheCapsuleAtAnySpeed()
        {
            Box(new Vector3(0f, 2f, 5f), new Vector3(10f, 4f, 0.05f));
            settings.GroundSpeed = 60f;
            settings.GroundAcceleration = 10000f;

            Run(120, 0f, 1f);

            Assert.Less(state.Position.z, 5f - 0.025f - settings.Radius + 0.01f);
            Assert.Greater(state.Position.z, 4f);
        }

        [Test]
        public void SlidesAlongAWall()
        {
            Box(new Vector3(3f, 2f, 0f), new Vector3(0.2f, 4f, 100f));

            Run(60, 1f, 1f);

            Assert.Less(state.Position.x, 3f - 0.1f - settings.Radius + 0.01f);
            Assert.Greater(state.Position.z, 3f);
        }

        [Test]
        public void ClimbsALowStep()
        {
            Box(new Vector3(0f, 0.15f, 3f), new Vector3(10f, 0.3f, 2f));
            float top = 0f;

            for (int i = 0; i < 90; i++)
            {
                Run(1, 0f, 1f);
                top = Mathf.Max(top, state.Position.y);
            }

            Assert.Greater(state.Position.z, 4.5f);

            // Edge contact of the round capsule may hover a few cm.
            Assert.That(top, Is.EqualTo(0.3f + settings.SkinWidth).Within(0.06f));
        }

        [Test]
        public void StopsAtAHighStep()
        {
            Box(new Vector3(0f, 0.6f, 3f), new Vector3(10f, 1.2f, 2f));

            Run(240, 0f, 1f);

            Assert.Less(state.Position.z, 2f - settings.Radius + 0.01f);
            Assert.That(state.Position.y, Is.EqualTo(settings.SkinWidth).Within(0.03f));
        }

        [Test]
        public void WalksUpAndDownARamp()
        {
            Box(new Vector3(0f, 1.5f, 6f), new Vector3(10f, 0.2f, 8f), pitch: -20f);

            Run(45, 0f, 1f);

            Assert.IsTrue(state.Grounded);
            Assert.Greater(state.Position.y, 0.8f);

            Run(90, 0f, -1f);

            Assert.IsTrue(state.Grounded);
            Assert.That(state.Position.y, Is.EqualTo(settings.SkinWidth).Within(0.1f));
        }

        [Test]
        public void JumpReachesTheExpectedHeightAndLands()
        {
            Run(5, 0f, 0f);
            Run(1, 0f, 0f, InputButtons.Jump);
            float peak = 0f;

            for (int i = 0; i < 90; i++)
            {
                Run(1, 0f, 0f);
                peak = Mathf.Max(peak, state.Position.y);
            }

            float expected = settings.JumpSpeed * settings.JumpSpeed / (2f * -settings.Gravity);

            Assert.That(peak, Is.EqualTo(expected).Within(0.15f));
            Assert.IsTrue(state.Grounded);
        }

        [Test]
        public void JumpPressedJustBeforeLandingIsBuffered()
        {
            Place(new Vector3(0f, 0.1f, 0f));

            Run(1, 0f, 0f, InputButtons.Jump);
            Run(30, 0f, 0f);

            Assert.Greater(state.Position.y, 0.05f, "buffered jump must fire on landing");
        }

        [Test]
        public void JumpIsAllowedShortlyAfterLeavingAnEdge()
        {
            Place(new Vector3(0f, 0.5f, 0f));
            Run(1, 0f, 0f, InputButtons.None);
            state.Position = new Vector3(0f, 1f, 0f);
            state.CoyoteTicks = settings.CoyoteTicks;
            state.Grounded = false;

            Run(1, 0f, 0f, InputButtons.Jump);

            Assert.Greater(state.Velocity.y, settings.JumpSpeed * 0.9f);
        }

        [Test]
        public void RestoreReplaysIdentically()
        {
            Box(new Vector3(0f, 0.15f, 4f), new Vector3(10f, 0.3f, 2f));
            Run(40, 0.3f, 1f, InputButtons.Jump);
            PlayerMoveState saved = state;
            Run(100, -0.5f, 1f);
            PlayerMoveState expected = state;

            state = saved;
            tick = 40;
            Run(100, -0.5f, 1f);

            Assert.AreEqual(expected.Position, state.Position);
            Assert.AreEqual(expected.Velocity, state.Velocity);
            Assert.AreEqual(expected.Grounded, state.Grounded);
            Assert.AreEqual(expected.CoyoteTicks, state.CoyoteTicks);
            Assert.AreEqual(expected.JumpBufferTicks, state.JumpBufferTicks);
        }

        [Test]
        public void ComponentCaptureRestoresEveryStateField()
        {
            GameObject go = new GameObject("Player");
            world.Add(go);
            PlayerMoveComponent move = go.AddComponent<PlayerMoveComponent>();
            move.Initialize(new Vector3(1f, 2f, 3f), 30f);
            PlayerSnapshot snapshot = move.Capture();
            PlayerInputFrame frame = new PlayerInputFrame(
                1,
                1,
                1,
                0f,
                1f,
                5f,
                7f,
                InputButtons.None,
                InputButtons.Jump,
                InputButtons.None);
            move.Step(frame, new TickContext(1, 1, Dt));

            move.Restore(snapshot);

            Assert.AreEqual(snapshot.Move.Position, move.State.Position);
            Assert.AreEqual(snapshot.Move.Velocity, move.State.Velocity);
            Assert.AreEqual(snapshot.Move.Yaw, move.State.Yaw);
            Assert.AreEqual(snapshot.Move.Pitch, move.State.Pitch);
            Assert.AreEqual(snapshot.Move.JumpBufferTicks, move.State.JumpBufferTicks);
            Assert.AreEqual(snapshot.Move.CoyoteTicks, move.State.CoyoteTicks);
            Assert.AreEqual(snapshot.Move.Position, go.transform.position);
        }

        [Test]
        public void SteppingDoesNotAllocateAfterWarmup()
        {
            Box(new Vector3(0f, 0.15f, 3f), new Vector3(10f, 0.3f, 2f));
            Run(60, 0.2f, 1f, InputButtons.Jump);
            long before = GC.GetAllocatedBytesForCurrentThread();

            Run(300, 0.2f, 1f);

            Assert.AreEqual(0L, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        private GameObject Box(Vector3 center, Vector3 size, float pitch = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(pitch, 0f, 0f));
            go.transform.localScale = size;
            world.Add(go);
            Physics.SyncTransforms();

            return go;
        }

        private void Place(Vector3 position)
        {
            PhysicsScene scene = SceneManager.GetActiveScene().GetPhysicsScene();
            system = new PlayerMoveSystem(settings, scene);
            state = new PlayerMoveState { Position = position };
            tick = 0;
        }

        private void Run(
            int ticks,
            float moveX,
            float moveY,
            InputButtons pressedFirst = InputButtons.None,
            float dt = Dt)
        {
            for (int i = 0; i < ticks; i++)
            {
                InputButtons pressed = i == 0 ? pressedFirst : InputButtons.None;
                PlayerInputFrame frame = new PlayerInputFrame(
                    ++tick,
                    1,
                    tick,
                    moveX,
                    moveY,
                    0f,
                    0f,
                    InputButtons.None,
                    pressed,
                    InputButtons.None);

                system.Step(ref state, frame, new TickContext(tick, 1, dt));
            }
        }
    }
}
