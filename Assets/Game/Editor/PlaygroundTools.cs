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
        private const string MaterialFolder = "Assets/Game/Scenes/Playground";
        private const string SkyMaterialPath = MaterialFolder + "/PlaygroundSky.mat";
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";

        [MenuItem("Tools/Dream Duel Arena/Create Player Prefab and Playground")]
        public static void Create()
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Game/Scenes", "Playground");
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
            ApplyLighting();
            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            camera.transform.SetPositionAndRotation(new Vector3(0f, 12f, -14f), Quaternion.Euler(38f, 0f, 0f));
            Block("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f), 0f, new Color(0.36f, 0.42f, 0.34f));
            Block("ThinWall", new Vector3(0f, 2f, 8f), new Vector3(8f, 4f, 0.05f), 0f, new Color(0.25f, 0.55f, 0.95f));
            Block("Step", new Vector3(-8f, 0.15f, 4f), new Vector3(4f, 0.3f, 2f), 0f, new Color(0.95f, 0.65f, 0.15f));
            Block("HighStep", new Vector3(-8f, 0.6f, 10f), new Vector3(4f, 1.2f, 2f), 0f, new Color(0.9f, 0.3f, 0.25f));
            Block("Ramp", new Vector3(8f, 1.5f, 6f), new Vector3(4f, 0.2f, 8f), -20f, new Color(0.65f, 0.4f, 0.85f));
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

        private static void ApplyLighting()
        {
            var sky = LoadOrCreate(SkyMaterialPath, "Skybox/Procedural");
            sky.SetFloat("_SunSize", 0.06f);
            sky.SetFloat("_AtmosphereThickness", 1.0f);
            sky.SetColor("_SkyTint", new Color(0.45f, 0.62f, 0.9f));
            sky.SetColor("_GroundColor", new Color(0.55f, 0.55f, 0.5f));
            sky.SetFloat("_Exposure", 1.3f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1.1f;

            var sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.4f;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            RenderSettings.sun = sun;
            DynamicGI.UpdateEnvironment();
        }

        private static Material LoadOrCreate(string path, string shaderName)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material ColorMaterial(string name, Color color)
        {
            var material = LoadOrCreate($"{MaterialFolder}/{name}.mat", "Universal Render Pipeline/Lit");
            material.color = color;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Block(string name, Vector3 center, Vector3 size, float pitch, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(pitch, 0f, 0f));
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = ColorMaterial(name, color);
        }
    }
}
