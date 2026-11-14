using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Tests
{
    // Drives the real PlayerControls asset through simulated devices; no Unity PlayerLoop callbacks are involved.
    public sealed class PlayerInputComponentTests : InputTestFixture
    {
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";
        private Keyboard keyboard;
        private Mouse mouse;
        private GameObject player;
        private PlayerInputComponent input;

        public override void Setup()
        {
            base.Setup();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            player = new GameObject("LocalPlayer");
            input = player.AddComponent<PlayerInputComponent>();
            input.Initialize(new EntityId(1), true, LoadControls());
        }

        public override void TearDown()
        {
            Object.Destroy(player);
            base.TearDown();
        }

        [Test]
        public void KeyboardTapBetweenTicksReachesTheNextCommandOnce()
        {
            Press(keyboard.spaceKey);
            Release(keyboard.spaceKey);
            var first = input.Buffer.Consume(1, 1);
            var second = input.Buffer.Consume(2, 1);
            Assert.That(first.WasPressed(InputButtons.Jump), Is.True);
            Assert.That(first.IsHeld(InputButtons.Jump), Is.False);
            Assert.That(second.WasPressed(InputButtons.Jump), Is.False);
        }

        [Test]
        public void BlockHoldAndReleaseComeFromTheRightMouseButton()
        {
            Press(mouse.rightButton);
            Assert.That(input.Buffer.Consume(1, 1).IsHeld(InputButtons.Block), Is.True);
            Release(mouse.rightButton);
            var released = input.Buffer.Consume(2, 1);
            Assert.That(released.WasReleased(InputButtons.Block), Is.True);
            Assert.That(released.IsHeld(InputButtons.Block), Is.False);
        }

        [Test]
        public void WasdProducesMoveAndMouseDeltaIsConsumedOnce()
        {
            Press(keyboard.dKey);
            Set(mouse.delta, new Vector2(3f, 4f));
            var first = input.Buffer.Consume(1, 1);
            var second = input.Buffer.Consume(2, 1);
            Assert.That(first.MoveX, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(first.LookDeltaX, Is.EqualTo(3f).Within(1e-4f));
            Assert.That(first.LookDeltaY, Is.EqualTo(4f).Within(1e-4f));
            Assert.That(second.LookDeltaX, Is.Zero);
        }

        [Test]
        public void DisabledContextStopsActionsAndKeepsKeysHeldAcrossThePauseFromCreatingEdges()
        {
            input.RequestContext(InputContext.Disabled);
            input.ApplyContext();
            Press(keyboard.spaceKey);
            Press(keyboard.leftShiftKey);
            Assert.That(input.Buffer.Consume(1, 1).Pressed, Is.EqualTo(InputButtons.None));
            input.RequestContext(InputContext.Gameplay);
            input.ApplyContext();
            var resumed = input.Buffer.Consume(2, 1);
            Assert.That(resumed.Pressed, Is.EqualTo(InputButtons.None));
            Assert.That(resumed.IsHeld(InputButtons.Jump), Is.True);
            Assert.That(resumed.IsHeld(InputButtons.Dash), Is.True);
        }

        [Test]
        public void DestroyingThePlayerUnbindsItsActions()
        {
            var buffer = input.Buffer;
            Object.DestroyImmediate(player);
            Assert.DoesNotThrow(() => Press(keyboard.spaceKey));
            Assert.That(buffer.Consume(1, 1).Pressed, Is.EqualTo(InputButtons.None));
        }

        private static InputActionAsset LoadControls()
        {
#if UNITY_EDITOR
            var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            Assert.That(asset, Is.Not.Null, "Missing " + ControlsPath);
            return asset;
#else
            return null;
#endif
        }
    }
}
