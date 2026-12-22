using UnityEngine;
using UnityEngine.InputSystem;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Tests
{
    // Drives the real PlayerControls asset through simulated devices; no Unity PlayerLoop callbacks are involved.
    public sealed class PlayerInputComponentTests : InputTestFixture
    {
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";
        private const float Tolerance = 1e-4f;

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

            PlayerInputFrame first = input.Buffer.Consume(1, 1);
            PlayerInputFrame second = input.Buffer.Consume(2, 1);

            Assert.That(first.WasPressed(InputButtons.Jump), Is.True);
            Assert.That(first.IsHeld(InputButtons.Jump), Is.False);
            Assert.That(second.WasPressed(InputButtons.Jump), Is.False);
        }

        [Test]
        public void AReboundJumpListensToTheNewKeyOnly()
        {
            InputActionAsset edited = Object.Instantiate(LoadControls());
            edited.FindAction("Player/Jump", true).ApplyBindingOverride(0, "<Keyboard>/j");
            input.SetBindingOverrides(edited.SaveBindingOverridesAsJson());
            Object.Destroy(edited);

            Press(keyboard.spaceKey);
            Release(keyboard.spaceKey);
            PlayerInputFrame oldKey = input.Buffer.Consume(1, 1);
            Press(keyboard.jKey);
            PlayerInputFrame newKey = input.Buffer.Consume(2, 1);

            Assert.That(oldKey.WasPressed(InputButtons.Jump), Is.False);
            Assert.That(newKey.WasPressed(InputButtons.Jump), Is.True);
        }

        [Test]
        public void SensitivityScalesTheMouseCounts()
        {
            input.SetLookScale(2.5f);

            Set(mouse.delta, new Vector2(2f, -4f));
            PlayerInputFrame frame = input.Buffer.Consume(1, 1);

            Assert.That(frame.LookDeltaX, Is.EqualTo(5f).Within(Tolerance));
            Assert.That(frame.LookDeltaY, Is.EqualTo(-10f).Within(Tolerance));
        }

        [Test]
        public void BlockHoldAndReleaseComeFromTheRightMouseButton()
        {
            Press(mouse.rightButton);
            PlayerInputFrame held = input.Buffer.Consume(1, 1);

            Release(mouse.rightButton);
            PlayerInputFrame released = input.Buffer.Consume(2, 1);

            Assert.That(held.IsHeld(InputButtons.Block), Is.True);
            Assert.That(released.WasReleased(InputButtons.Block), Is.True);
            Assert.That(released.IsHeld(InputButtons.Block), Is.False);
        }

        [Test]
        public void WasdProducesMoveAndMouseDeltaIsConsumedOnce()
        {
            Press(keyboard.dKey);
            Set(mouse.delta, new Vector2(3f, 4f));

            PlayerInputFrame first = input.Buffer.Consume(1, 1);
            PlayerInputFrame second = input.Buffer.Consume(2, 1);

            Assert.That(first.MoveX, Is.EqualTo(1f).Within(Tolerance));
            Assert.That(first.LookDeltaX, Is.EqualTo(3f).Within(Tolerance));
            Assert.That(first.LookDeltaY, Is.EqualTo(4f).Within(Tolerance));
            Assert.That(second.LookDeltaX, Is.Zero);
        }

        [Test]
        public void DisabledContextStopsActionsAndKeepsKeysHeldAcrossThePauseFromCreatingEdges()
        {
            input.RequestContext(InputContext.Disabled);
            input.ApplyContext();
            Press(keyboard.spaceKey);
            Press(keyboard.leftShiftKey);
            PlayerInputFrame paused = input.Buffer.Consume(1, 1);

            input.RequestContext(InputContext.Gameplay);
            input.ApplyContext();
            PlayerInputFrame resumed = input.Buffer.Consume(2, 1);

            Assert.That(paused.Pressed, Is.EqualTo(InputButtons.None));
            Assert.That(resumed.Pressed, Is.EqualTo(InputButtons.None));
            Assert.That(resumed.IsHeld(InputButtons.Jump), Is.True);
            Assert.That(resumed.IsHeld(InputButtons.Dash), Is.True);
        }

        [Test]
        public void DestroyingThePlayerUnbindsItsActions()
        {
            InputBuffer buffer = input.Buffer;

            Object.DestroyImmediate(player);

            Assert.DoesNotThrow(() => Press(keyboard.spaceKey));
            Assert.That(buffer.Consume(1, 1).Pressed, Is.EqualTo(InputButtons.None));
        }

        private static InputActionAsset LoadControls()
        {
#if UNITY_EDITOR
            InputActionAsset asset = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            Assert.That(asset, Is.Not.Null, "Missing " + ControlsPath);
            return asset;
#else
            return null;
#endif
        }
    }
}
