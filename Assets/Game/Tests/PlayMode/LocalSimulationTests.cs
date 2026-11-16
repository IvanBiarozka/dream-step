using DreamDuelArena.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using EntityId = DreamDuelArena.Gameplay.Player.EntityId;

namespace DreamDuelArena.Tests
{
    public sealed class LocalSimulationTests : InputTestFixture
    {
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";

        private Keyboard keyboard;
        private GameObject floor;
        private GameObject player;
        private LocalSimulationSystem simulation;
        private PlayerMoveComponent move;

        public override void Setup()
        {
            base.Setup();

            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();

            floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(100f, 1f, 100f);
            Physics.SyncTransforms();

            player = new GameObject("Player");
            PlayerInputComponent input = player.AddComponent<PlayerInputComponent>();
            move = player.AddComponent<PlayerMoveComponent>();
            InputActionAsset controls = LoadControls();
            input.Initialize(new EntityId(1), true, controls);
            move.Initialize(new Vector3(0f, 0.03f, 0f), 0f);

            PlayerRegistry registry = new PlayerRegistry();
            registry.Register(new PlayerEntity(new EntityId(1), true, input, move));
            InputCollectSystem collect = new InputCollectSystem(registry);
            collect.SetContext(InputContext.Gameplay);
            collect.TickFrame(0f);
            simulation = new LocalSimulationSystem(registry, collect);
        }

        public override void TearDown()
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(floor);
            base.TearDown();
        }

        [Test]
        public void FrameTimeBecomesWholeTicksAndKeepsTheRemainder()
        {
            simulation.TickFrame(0.055f); // 3 ticks of 1/60 s plus 0.005 s

            Assert.That(simulation.Tick, Is.EqualTo(3u));
            Assert.That(simulation.Alpha, Is.InRange(0f, 1f));

            simulation.TickFrame(0.005f);

            Assert.That(simulation.Tick, Is.EqualTo(3u), "the remainder alone is less than a tick");

            simulation.TickFrame(0.01f);

            Assert.That(simulation.Tick, Is.EqualTo(4u), "the carried remainder completes a tick");
        }

        [Test]
        public void ALongStallIsCappedInsteadOfCatchingUp()
        {
            simulation.TickFrame(10f);

            Assert.That(simulation.Tick, Is.EqualTo(5u));
            Assert.That(simulation.Alpha, Is.EqualTo(0f));
        }

        [Test]
        public void HeldForwardKeyMovesThePlayerAlongItsYaw()
        {
            Press(keyboard.wKey);

            for (int i = 0; i < 60; i++)
                simulation.TickFrame(LocalSimulationSystem.TickDelta);

            Assert.That(move.State.Position.z, Is.GreaterThan(3f));
            Assert.That(move.State.Position.x, Is.EqualTo(0f).Within(1e-3f));
        }

        private static InputActionAsset LoadControls()
        {
#if UNITY_EDITOR
            InputActionAsset asset = UnityEditor.AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            Assert.That(asset, Is.Not.Null);

            return asset;
#else
            throw new System.NotSupportedException("Controls are loaded from the asset database.");
#endif
        }
    }
}
