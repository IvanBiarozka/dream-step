using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Tests
{
    public sealed class PlayerBodyTiltTests
    {
        private GameObject player;
        private GameObject body;
        private PlayerMoveComponent move;
        private PlayerBodyTiltSystem system;

        [SetUp]
        public void SetUp()
        {
            player = new GameObject("Player");
            body = new GameObject("Body");
            body.transform.SetParent(player.transform, false);
            PlayerInputComponent input = player.AddComponent<PlayerInputComponent>();
            move = player.AddComponent<PlayerMoveComponent>();
            typeof(PlayerMoveComponent)
                .GetField("body", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(move, body.transform);
            move.Initialize(Vector3.zero, 0f);

            PlayerRegistry registry = new PlayerRegistry();
            registry.Register(new PlayerEntity(new EntityId(1), true, input, move));
            system = new PlayerBodyTiltSystem(registry);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(player);
        }

        [Test]
        public void BodyLeansAwayFromAWallOnTheRight()
        {
            RestoreWallRun(new Vector3(-1f, 0f, 0f));

            system.TickFrame(1f);

            Assert.That(move.BodyRoll, Is.EqualTo(move.Settings.WallRunTiltDegrees).Within(0.01f));
            Assert.That(body.transform.up.x, Is.LessThan(-0.4f), "the top of the body leans left, away from the wall");
        }

        [Test]
        public void BodyLeansAwayFromAWallOnTheLeft()
        {
            RestoreWallRun(new Vector3(1f, 0f, 0f));

            system.TickFrame(1f);

            Assert.That(move.BodyRoll, Is.EqualTo(-move.Settings.WallRunTiltDegrees).Within(0.01f));
            Assert.That(body.transform.up.x, Is.GreaterThan(0.4f), "the top leans right, away from the wall");
        }

        [Test]
        public void BodyStraightensAfterTheWallRunAndTurnsGradually()
        {
            RestoreWallRun(new Vector3(-1f, 0f, 0f));
            system.TickFrame(1f);

            move.Restore(new PlayerSnapshot(new PlayerMoveState()));
            system.TickFrame(0.05f);

            float step = move.Settings.TiltDegreesPerSecond * 0.05f;
            Assert.That(move.BodyRoll, Is.EqualTo(move.Settings.WallRunTiltDegrees - step).Within(0.01f));

            system.TickFrame(1f);

            Assert.That(move.BodyRoll, Is.EqualTo(0f).Within(0.01f));
        }

        private void RestoreWallRun(Vector3 wallNormal)
        {
            PlayerMoveState state = new PlayerMoveState { IsWallRunning = true, WallNormal = wallNormal };
            move.Restore(new PlayerSnapshot(state));
        }
    }
}
