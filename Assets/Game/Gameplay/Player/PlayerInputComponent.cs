using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamDuelArena.Gameplay.Player
{
    /// <summary>
    /// Holds the input buffer and Input System bindings of one player entity. It has no Update:
    /// callbacks only latch values, InputCollectSystem reads them when the application loop asks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerInputComponent : MonoBehaviour
    {
        private const string PlayerMapName = "Player";

        [SerializeField] private InputActionAsset controls;

        private readonly InputBuffer buffer = new InputBuffer();
        private InputActionAsset runtimeControls;
        private InputActionMap map;
        private InputAction move, look;
        private readonly ButtonBinding[] buttons = new ButtonBinding[InputButtonsInfo.Count];
        private Action<InputAction.CallbackContext> onMove, onLook;
        private bool initialized, bound;

        public EntityId Id { get; private set; }
        public bool IsLocal { get; private set; }
        public InputBuffer Buffer => buffer;

        /// <summary>Called once by the entity factory. Remote entities never touch the Input System.</summary>
        public void Initialize(EntityId id, bool isLocal, InputActionAsset controlsOverride = null)
        {
            if (initialized) throw new InvalidOperationException("PlayerInputComponent is already initialized.");
            initialized = true;
            Id = id;
            IsLocal = isLocal;
            if (controlsOverride != null) controls = controlsOverride;
            if (isLocal && isActiveAndEnabled) Bind();
        }

        public void RequestContext(InputContext context) { buffer.RequestContext(context); }

        /// <summary>Applies a requested input context and syncs the action map; the frame pass calls this.</summary>
        public void ApplyContext()
        {
            // Enable the map before the buffer: a key held across a pause then updates held state
            // without creating a spurious press edge. Disable it after the buffer stops accepting edges.
            if (bound && buffer.RequestedContext == InputContext.Gameplay && !map.enabled) map.Enable();
            buffer.ApplyContext();
            if (bound && buffer.Context != InputContext.Gameplay && map.enabled) map.Disable();
        }

        private void OnEnable() { if (initialized && IsLocal) Bind(); }
        private void OnDisable() { Unbind(); }
        private void OnDestroy() { Unbind(); }

        private void Bind()
        {
            if (bound) return;
            if (controls == null) throw new InvalidOperationException("Local PlayerInputComponent needs an InputActionAsset.");
            // A clone keeps enabled state and bindings private to this entity.
            runtimeControls = Instantiate(controls);
            map = runtimeControls.FindActionMap(PlayerMapName, true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            onMove = ctx => { var v = ctx.ReadValue<Vector2>(); buffer.SetMove(v.x, v.y); };
            onLook = ctx => { var v = ctx.ReadValue<Vector2>(); buffer.AddLook(v.x, v.y); };
            move.performed += onMove; move.canceled += onMove;
            look.performed += onLook;
            for (int i = 0; i < buttons.Length; i++)
                buttons[i] = new ButtonBinding(map.FindAction(ActionName(i), true), InputButtonsInfo.FromIndex(i), buffer);
            bound = true;
            if (buffer.RequestedContext == InputContext.Gameplay) map.Enable();
        }

        private void Unbind()
        {
            if (!bound) return;
            bound = false;
            map.Disable();
            move.performed -= onMove; move.canceled -= onMove;
            look.performed -= onLook;
            for (int i = 0; i < buttons.Length; i++) buttons[i]?.Dispose();
            buffer.Clear();
            if (runtimeControls != null)
            {
                if (UnityEngine.Application.isPlaying) Destroy(runtimeControls);
                else DestroyImmediate(runtimeControls);
            }
            runtimeControls = null; map = null; move = null; look = null;
        }

        private static string ActionName(int index) => ((InputButtons)(1 << index)).ToString();

        private sealed class ButtonBinding : IDisposable
        {
            private readonly InputAction action;
            private readonly Action<InputAction.CallbackContext> onPerformed, onCanceled;

            public ButtonBinding(InputAction action, InputButtons button, InputBuffer buffer)
            {
                this.action = action;
                onPerformed = _ => buffer.Press(button);
                onCanceled = _ => buffer.Release(button);
                action.performed += onPerformed;
                action.canceled += onCanceled;
            }

            public void Dispose()
            {
                action.performed -= onPerformed;
                action.canceled -= onCanceled;
            }
        }
    }
}
