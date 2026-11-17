using System.Collections.Generic;
using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DreamDuelArena.Tests
{
    /// <summary>
    /// Drives PlayerMoveSystem directly on a physics scene built from primitives;
    /// no frames or network involved. Every test starts on a large floor.
    /// </summary>
    public abstract class MotorTestBase
    {
        protected const float Dt = 1f / 60f;

        // Resting pose: SkinWidth above the floor.
        protected static readonly Vector3 Rest = new Vector3(0f, 0.03f, 0f);

        protected readonly List<GameObject> world = new List<GameObject>();
        protected MotorSettings settings;
        protected PlayerMoveSystem system;
        protected PlayerMoveState state;
        protected PlayerActionSystem actionSystem;
        protected PlayerActionState actions;
        protected uint tick;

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

        protected GameObject Box(Vector3 center, Vector3 size, float pitch = 0f)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(pitch, 0f, 0f));
            go.transform.localScale = size;
            world.Add(go);
            Physics.SyncTransforms();

            return go;
        }

        protected void Place(Vector3 position)
        {
            PhysicsScene scene = SceneManager.GetActiveScene().GetPhysicsScene();
            system = new PlayerMoveSystem(settings, scene);
            actionSystem = new PlayerActionSystem(settings);
            actions = default;
            state = new PlayerMoveState { Position = position };
            tick = 0;
        }

        protected void Run(
            int ticks,
            float moveX,
            float moveY,
            InputButtons pressedFirst = InputButtons.None,
            float dt = Dt,
            float lookX = 0f,
            float lookY = 0f,
            InputButtons held = InputButtons.None)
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
                    lookX,
                    lookY,
                    held,
                    pressed,
                    InputButtons.None);

                actionSystem.Step(ref actions, state, frame);
                system.Step(ref state, frame, new TickContext(tick, 1, dt), actions);
            }
        }
    }
}
