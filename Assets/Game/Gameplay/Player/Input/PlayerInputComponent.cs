using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamDuelArena.Gameplay.Player
{
    using Application = UnityEngine.Application;

    /// <summary>
    /// Holds the input buffer and Input System bindings of one player entity. It has no Update:
    /// callbacks only latch values, InputCollectSystem reads them when the application loop asks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInputComponent : MonoBehaviour
    {
        private const string PlayerMapName = "Player";
        private const string MoveActionName = "Move";
        private const string LookActionName = "Look";

        [SerializeField] private InputActionAsset controls;

        private readonly ButtonBinding[] buttons = new ButtonBinding[InputButtonsInfo.Count];
        private readonly InputBuffer buffer = new InputBuffer();
        private InputActionAsset runtimeControls;
        private InputActionMap map;
        private InputAction move;
        private InputAction look;
        private bool isInitialized;
        private bool isBound;
        private float lookScale = 1f;
        private string bindingOverrides = string.Empty;

        public EntityId Id { get; private set; }
        public bool IsLocal { get; private set; }
        public InputBuffer Buffer => buffer;

        private void OnEnable()
        {
            if (isInitialized && IsLocal)
                Bind();
        }

        private void OnDisable() => Unbind();

        private void OnDestroy() => Unbind();

        /// <summary>Called once by the entity factory. Remote entities never touch the Input System.</summary>
        public void Initialize(EntityId id, bool isLocal, InputActionAsset controlsOverride = null)
        {
            if (isInitialized)
                throw new InvalidOperationException("PlayerInputComponent is already initialized.");

            isInitialized = true;
            Id = id;
            IsLocal = isLocal;

            if (controlsOverride != null)
                controls = controlsOverride;

            if (isLocal && isActiveAndEnabled)
                Bind();
        }

        public void RequestContext(InputContext context) => buffer.RequestContext(context);

        /// <summary>The player's mouse sensitivity: mouse counts are multiplied before they reach the buffer.</summary>
        public void SetLookScale(float scale) => lookScale = scale;

        /// <summary>The player's own keys (Input System override JSON); empty restores the defaults.</summary>
        public void SetBindingOverrides(string json)
        {
            bindingOverrides = json ?? string.Empty;

            if (!isBound)
                return;

            map.Disable();
            ApplyBindingOverrides();
            map.Enable();
        }

        /// <summary>
        /// Applies the requested input context at the frame pass. The action map stays enabled in every context:
        /// the buffer tracks held keys while Disabled and drops only edges and look.
        /// </summary>
        public void ApplyContext() => buffer.ApplyContext();

        /// <summary>Works on a clone of the controls, so enabled state and bindings stay private.</summary>
        private void Bind()
        {
            if (isBound)
                return;

            if (controls == null)
                throw new InvalidOperationException("Local PlayerInputComponent needs an InputActionAsset.");

            runtimeControls = Instantiate(controls);
            map = runtimeControls.FindActionMap(PlayerMapName, true);
            move = map.FindAction(MoveActionName, true);
            look = map.FindAction(LookActionName, true);
            ApplyBindingOverrides();

            SubscribeToAxes();
            CreateButtonBindings();

            isBound = true;
            map.Enable();
        }

        private void Unbind()
        {
            if (!isBound)
                return;

            isBound = false;
            map.Disable();

            UnsubscribeFromAxes();
            DisposeButtonBindings();
            buffer.Clear();
            DestroyRuntimeControls();

            runtimeControls = null;
            map = null;
            move = null;
            look = null;
        }

        private void ApplyBindingOverrides()
        {
            runtimeControls.RemoveAllBindingOverrides();

            if (bindingOverrides.Length > 0)
                runtimeControls.LoadBindingOverridesFromJson(bindingOverrides);
        }

        private void SubscribeToAxes()
        {
            move.performed += OnMove;
            move.canceled += OnMove;
            look.performed += OnLook;
        }

        private void UnsubscribeFromAxes()
        {
            move.performed -= OnMove;
            move.canceled -= OnMove;
            look.performed -= OnLook;
        }

        private void CreateButtonBindings()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                InputButtons button = InputButtonsInfo.FromIndex(i);
                InputAction action = map.FindAction(button.ToString(), true);
                buttons[i] = new ButtonBinding(action, button, buffer);
            }
        }

        private void DisposeButtonBindings()
        {
            for (int i = 0; i < buttons.Length; i++)
                buttons[i]?.Dispose();
        }

        private void DestroyRuntimeControls()
        {
            if (runtimeControls == null)
                return;

            if (Application.isPlaying)
                Destroy(runtimeControls);
            else
                DestroyImmediate(runtimeControls);
        }

        private void OnMove(InputAction.CallbackContext context)
        {
            Vector2 value = context.ReadValue<Vector2>();
            buffer.SetMove(value.x, value.y);
        }

        private void OnLook(InputAction.CallbackContext context)
        {
            Vector2 value = context.ReadValue<Vector2>();
            buffer.AddLook(value.x * lookScale, value.y * lookScale);
        }

        private sealed class ButtonBinding : IDisposable
        {
            private readonly InputAction action;
            private readonly InputButtons button;
            private readonly InputBuffer buffer;

            public ButtonBinding(InputAction action, InputButtons button, InputBuffer buffer)
            {
                this.action = action;
                this.button = button;
                this.buffer = buffer;

                action.performed += OnPerformed;
                action.canceled += OnCanceled;
            }

            public void Dispose()
            {
                action.performed -= OnPerformed;
                action.canceled -= OnCanceled;
            }

            private void OnPerformed(InputAction.CallbackContext context) => buffer.Press(button);

            private void OnCanceled(InputAction.CallbackContext context) => buffer.Release(button);
        }
    }
}
