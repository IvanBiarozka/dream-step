using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using DreamDuelArena.Bootstrap;
using DreamDuelArena.Gameplay.Combat;
using DreamDuelArena.Gameplay.Player;

namespace DreamDuelArena.Editor
{
    /// <summary>T04 helpers: the Player prefab and a movement test area with a thin wall, a step and a ramp.</summary>
    public static class PlaygroundTools
    {
        public const string ScenePath = "Assets/Game/Scenes/Playground.unity";

        public const string PrefabPath = "Assets/Game/Gameplay/Player/Player.prefab";
        private const string MaterialFolder = "Assets/Game/Scenes/Playground";
        private const string SkyMaterialPath = MaterialFolder + "/PlaygroundSky.mat";
        private const string ConfigPath = "Assets/Game/Gameplay/Player/Movement/MovementConfig.asset";
        private const string ControlsPath = "Assets/Game/Gameplay/Player/Input/PlayerControls.inputactions";

        private const float SkySunSize = 0.06f;
        private const float SkyAtmosphereThickness = 1.0f;
        private const float SkyExposure = 1.3f;
        private const float AmbientIntensity = 1.1f;
        private const float SunIntensity = 1.4f;
        private const float SunPitchDegrees = 52f;
        private const float SunYawDegrees = -35f;
        private const float MaterialSmoothness = 0.15f;

        private static readonly Color SkyTint = new Color(0.45f, 0.62f, 0.9f);
        private static readonly Color SkyGroundColor = new Color(0.55f, 0.55f, 0.5f);
        private static readonly Color SunColor = new Color(1f, 0.96f, 0.88f);

        [MenuItem("Tools/Dream Duel Arena/Create Player Prefab and Playground")]
        public static void Create()
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
                AssetDatabase.CreateFolder("Assets/Game/Scenes", "Playground");

            InputActionAsset controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath);

            if (controls == null)
            {
                Debug.LogError("Playground: missing " + ControlsPath);
                return;
            }

            GameObject prefab = CreatePlayerPrefab(controls);
            CreatePlaygroundScene(prefab, controls);

            AssetDatabase.Refresh();
            Debug.Log("Player prefab and Playground scene created.");
        }

        private static GameObject CreatePlayerPrefab(InputActionAsset controls)
        {
            GameObject root = new GameObject("Player");
            PlayerMoveComponent move = root.AddComponent<PlayerMoveComponent>();
            SerializedObject moveFields = new SerializedObject(move);
            moveFields.FindProperty("config").objectReferenceValue = LoadOrCreateConfig();
            root.AddComponent<PlayerActionComponent>();
            root.AddComponent<PlayerCombatComponent>();

            PlayerInputComponent input = root.AddComponent<PlayerInputComponent>();
            SerializedObject serialized = new SerializedObject(input);
            serialized.FindProperty("controls").objectReferenceValue = controls;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            // The motor casts the capsule itself; the visual has no collider so it never blocks those casts.
            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(root.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            visual.transform.localScale = new Vector3(0.8f, 0.9f, 0.8f);

            moveFields.FindProperty("body").objectReferenceValue = visual.transform;
            moveFields.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static MovementConfig LoadOrCreateConfig()
        {
            MovementConfig config = AssetDatabase.LoadAssetAtPath<MovementConfig>(ConfigPath);

            if (config != null)
                return config;

            config = ScriptableObject.CreateInstance<MovementConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        private static void CreatePlaygroundScene(GameObject prefab, InputActionAsset controls)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ApplyLighting();

            GameObject camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener))
            {
                tag = "MainCamera",
            };
            camera.transform.SetPositionAndRotation(new Vector3(0f, 12f, -14f), Quaternion.Euler(38f, 0f, 0f));

            CreateObstacles();

            Transform spawn = new GameObject("Spawn").transform;
            spawn.position = new Vector3(0f, 0.03f, -4f);

            GameObject launcherObject = new GameObject("Playground", typeof(PlaygroundLauncher));
            PlaygroundLauncher launcher = launcherObject.GetComponent<PlaygroundLauncher>();
            SerializedObject launcherFields = new SerializedObject(launcher);
            launcherFields.FindProperty("playerPrefab").objectReferenceValue = prefab;
            launcherFields.FindProperty("controls").objectReferenceValue = controls;
            launcherFields.FindProperty("spawnPoint").objectReferenceValue = spawn;
            launcherFields.FindProperty("viewCamera").objectReferenceValue = camera.GetComponent<Camera>();
            launcherFields.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        public static void CreateObstacles()
        {
            Block("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f), 0f, new Color(0.36f, 0.42f, 0.34f));
            Block("ThinWall", new Vector3(0f, 2f, 8f), new Vector3(8f, 4f, 0.05f), 0f, new Color(0.25f, 0.55f, 0.95f));
            Block("Step", new Vector3(-8f, 0.15f, 4f), new Vector3(4f, 0.3f, 2f), 0f, new Color(0.95f, 0.65f, 0.15f));
            Block("HighStep", new Vector3(-8f, 0.6f, 10f), new Vector3(4f, 1.2f, 2f), 0f, new Color(0.9f, 0.3f, 0.25f));
            Block("Ramp", new Vector3(8f, 1.5f, 6f), new Vector3(4f, 0.2f, 8f), -20f, new Color(0.65f, 0.4f, 0.85f));
            Block(
                "WallRunWall",
                new Vector3(16f, 3f, 6f),
                new Vector3(0.4f, 6f, 30f),
                0f,
                new Color(0.2f, 0.75f, 0.7f),
                isWallRun: true);
            Block(
                "BounceWall",
                new Vector3(22f, 3f, 6f),
                new Vector3(0.4f, 6f, 30f),
                0f,
                new Color(0.85f, 0.8f, 0.25f),
                isWallRun: true);
            Block(
                "PlainWall",
                new Vector3(28f, 3f, 6f),
                new Vector3(0.4f, 6f, 30f),
                0f,
                new Color(0.6f, 0.6f, 0.62f));
            Block(
                "LowCeiling",
                new Vector3(-16f, 1.4f, -4f),
                new Vector3(4f, 0.4f, 8f),
                0f,
                new Color(0.8f, 0.45f, 0.55f));
            Block(
                "DashBarrier",
                new Vector3(6f, 1.5f, -2f),
                new Vector3(0.05f, 3f, 6f),
                0f,
                new Color(0.95f, 0.95f, 0.95f));
        }

        public static void ApplyLighting()
        {
            Material sky = LoadOrCreate(SkyMaterialPath, "Skybox/Procedural");
            sky.SetFloat("_SunSize", SkySunSize);
            sky.SetFloat("_AtmosphereThickness", SkyAtmosphereThickness);
            sky.SetColor("_SkyTint", SkyTint);
            sky.SetColor("_GroundColor", SkyGroundColor);
            sky.SetFloat("_Exposure", SkyExposure);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = AmbientIntensity;

            Light sun = new GameObject("Sun", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = SunIntensity;
            sun.color = SunColor;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(SunPitchDegrees, SunYawDegrees, 0f);
            RenderSettings.sun = sun;
            DynamicGI.UpdateEnvironment();
        }

        public static Material ColorMaterial(string name, Color color)
        {
            Material material = LoadOrCreate($"{MaterialFolder}/{name}.mat", "Universal Render Pipeline/Lit");
            material.color = color;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", MaterialSmoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>A coloured box of the greybox; isWallRun marks it as a wall the player can run along.</summary>
        public static void Block(
            string name,
            Vector3 center,
            Vector3 size,
            float pitch,
            Color color,
            bool isWallRun = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(pitch, 0f, 0f));
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = ColorMaterial(name, color);

            if (isWallRun)
                go.AddComponent<WallRunSurfaceComponent>();
        }

        private static Material LoadOrCreate(string path, string shaderName)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material != null)
                return material;

            material = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
