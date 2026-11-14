using DreamDuelArena.Bootstrap;
using DreamDuelArena.Gameplay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DreamDuelArena.Editor
{
    /// <summary>T04 helpers: the Player prefab and a movement test area with a thin wall, a step and a ramp.</summary>
    public static class PlaygroundTools
    {
        private const string PrefabPath = "Assets/Game/Gameplay/Player/Player.prefab";
        public const string ScenePath = "Assets/Game/Scenes/Playground.unity";
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";

        [MenuItem("Tools/Dream Duel Arena/Create Player Prefab and Playground")]
        public static void Create()
        {
            var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);
            if (controls == null) { Debug.LogError("Playground: missing " + ControlsPath); return; }

            var root = new GameObject("Player");
            root.AddComponent<PlayerMoveComponent>();
            var input = root.AddComponent<PlayerInputComponent>();
            var serialized = new SerializedObject(input);
            serialized.FindProperty("controls").objectReferenceValue = controls;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            // The motor casts the capsule itself; the visual has no collider so it never blocks those casts.
            var visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            visual.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Light", typeof(Light)).GetComponent<Light>().type = LightType.Directional;
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            camera.transform.SetPositionAndRotation(new Vector3(0f, 12f, -14f), Quaternion.Euler(38f, 0f, 0f));
            Block("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f), 0f);
            Block("ThinWall", new Vector3(0f, 2f, 8f), new Vector3(8f, 4f, 0.05f), 0f);
            Block("Step", new Vector3(-8f, 0.15f, 4f), new Vector3(4f, 0.3f, 2f), 0f);
            Block("HighStep", new Vector3(-8f, 0.6f, 10f), new Vector3(4f, 1.2f, 2f), 0f);
            Block("Ramp", new Vector3(8f, 1.5f, 6f), new Vector3(4f, 0.2f, 8f), -20f);
            var spawn = new GameObject("Spawn").transform;
            spawn.position = new Vector3(0f, 0.03f, -4f);
            var launcher = new GameObject("Playground", typeof(PlaygroundLauncher)).GetComponent<PlaygroundLauncher>();
            var launcherFields = new SerializedObject(launcher);
            launcherFields.FindProperty("playerPrefab").objectReferenceValue = prefab;
            launcherFields.FindProperty("controls").objectReferenceValue = controls;
            launcherFields.FindProperty("spawnPoint").objectReferenceValue = spawn;
            launcherFields.FindProperty("viewCamera").objectReferenceValue = camera.GetComponent<Camera>();
            launcherFields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log("Player prefab and Playground scene created.");
        }

        private static void Block(string name, Vector3 center, Vector3 size, float pitch)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(pitch, 0f, 0f));
            go.transform.localScale = size;
        }
    }
}
