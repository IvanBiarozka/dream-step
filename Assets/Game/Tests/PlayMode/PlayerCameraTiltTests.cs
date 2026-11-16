using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Tests
{
    public sealed class PlayerCameraTiltTests
    {
        private GameObject player;
        private GameObject cameraObject;
        private PlayerMoveComponent move;
        private PlayerBodyTiltSystem tilt;
        private PlayerCameraSystem cameraSystem;

        [SetUp]
        public void SetUp()
        {
            player = new GameObject("Player");
            cameraObject = new GameObject("Camera");
            PlayerInputComponent input = player.AddComponent<PlayerInputComponent>();
            move = player.AddComponent<PlayerMoveComponent>();
            move.Initialize(Vector3.zero, 0f);

            PlayerRegistry registry = new PlayerRegistry();
            registry.Register(new PlayerEntity(new EntityId(1), true, input, move));
            tilt = new PlayerBodyTiltSystem(registry);
            LocalSimulationSystem simulation = new LocalSimulationSystem(registry, null);
            cameraSystem = new PlayerCameraSystem(registry, simulation, cameraObject.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(cameraObject);
        }

        [Test]
        public void CameraRollsTwoAndAHalfTimesLessThanTheBody()
        {
            RestoreWallRun(yaw: 0f);

            tilt.TickFrame(1f);
            cameraSystem.TickFrame(0f);

            float bodyRoll = move.Settings.WallRunTiltDegrees;
            float expected = bodyRoll * move.Settings.CameraTiltFactor;
            float actual = Mathf.DeltaAngle(0f, cameraObject.transform.eulerAngles.z);
            Assert.That(actual, Is.EqualTo(expected).Within(0.05f));
            Assert.That(Mathf.Abs(actual), Is.LessThan(Mathf.Abs(bodyRoll) / 2f));
        }

        [Test]
        public void LookingAwayFromTheWallTurnsInThePlaneTiltedLikeTheBody()
        {
            RestoreWallRun(yaw: -70f);

            tilt.TickFrame(1f);
            cameraSystem.TickFrame(0f);

            Assert.That(cameraObject.transform.forward.y, Is.LessThan(-0.3f));
        }

        [Test]
        public void CameraIsLevelOutsideAWallRun()
        {
            move.Restore(new PlayerSnapshot(new PlayerMoveState { Yaw = 40f }));

            tilt.TickFrame(1f);
            cameraSystem.TickFrame(0f);

            Assert.That(cameraObject.transform.forward.y, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(Mathf.DeltaAngle(0f, cameraObject.transform.eulerAngles.z), Is.EqualTo(0f).Within(1e-3f));
        }

        private void RestoreWallRun(float yaw)
        {
            PlayerMoveState state = new PlayerMoveState
            {
                IsWallRunning = true,
                WallNormal = new Vector3(-1f, 0f, 0f),
                Velocity = new Vector3(0f, 0f, 8f),
                Yaw = yaw,
            };
            move.Restore(new PlayerSnapshot(state));
        }
    }
}
