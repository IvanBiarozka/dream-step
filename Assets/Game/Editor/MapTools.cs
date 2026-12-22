using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using DreamDuelArena.Gameplay.Maps;
using DreamDuelArena.Gameplay.Match;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;

namespace DreamDuelArena.Editor
{
    /// <summary>
    /// Map scenes and their delivery: each map is its own scene with a MapComponent root (spawns, boundary) and
    /// its geometry, items and capture point under it, registered in the Addressables group "Maps" under its
    /// scene name. Two greybox stand-ins exist until the real maps are built: the spike test ground and a flat
    /// box. The catalog lists them; content is built before every player build.
    /// </summary>
    public static class MapTools
    {
        public const string MapFolder = "Assets/Game/Scenes/Maps";
        public const string CatalogPath = MapFolder + "/MapCatalog.asset";

        private const string GroupName = "Maps";
        private const string MapLabel = "map";
        private const string SpikeId = "spike";
        private const string SpikeScene = "MapSpike";
        private const string FlatId = "flat";
        private const string FlatScene = "MapFlat";
        private const float SpawnHeight = 0.03f;
        private const float ItemHeight = 0.5f;
        private const float CaptureDiscDiameter = 5f; // twice the default zone radius
        private const float CaptureDiscThickness = 0.02f;
        private const float FlatHalfSize = 20f;
        private const float FlatWallHeight = 4f;
        private const float FlatWallThickness = 0.4f;

        // Next to the wall-run wall for odd owner ids (the wall bot of the prediction run) and in open floor.
        private static readonly Vector3[] SpikeSpawns =
        {
            new Vector3(0f, SpawnHeight, -4f),
            new Vector3(15.37f, SpawnHeight, -6f),
        };

        private static readonly Vector3 SpikeCapturePoint = new Vector3(4f, 0.01f, -10f);
        private static readonly Vector3 FlatSpawn = new Vector3(0f, SpawnHeight, -14f);
        private static readonly Color CaptureColor = new Color(0.95f, 0.85f, 0.2f);
        private static readonly Color FlatFloorColor = new Color(0.4f, 0.4f, 0.45f);
        private static readonly Color FlatWallColor = new Color(0.55f, 0.5f, 0.45f);

        [MenuItem("Tools/Dream Duel Arena/Maps/Create Map Scenes")]
        public static void CreateMaps()
        {
            CreateSpikeMap();
            CreateFlatMap();
            LoadOrCreateCatalog();
            RegisterInAddressables();
            Debug.Log("Maps: created " + SpikeScene + " and " + FlatScene);
        }

        /// <summary>Builds the Addressables content players load maps from; every player build needs it.</summary>
        [MenuItem("Tools/Dream Duel Arena/Maps/Build Map Content")]
        public static bool BuildContent()
        {
            RegisterInAddressables();
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);

            if (!string.IsNullOrEmpty(result.Error))
            {
                Debug.LogError("Maps: content build failed: " + result.Error);
                return false;
            }

            Debug.Log($"Maps: content built in {result.Duration:F1}s");
            return true;
        }

        public static MapCatalog LoadOrCreateCatalog()
        {
            MapCatalog existing = AssetDatabase.LoadAssetAtPath<MapCatalog>(CatalogPath);

            if (existing != null)
                return existing;

            MapCatalog catalog = ScriptableObject.CreateInstance<MapCatalog>();
            catalog.Replace(new[]
            {
                Definition(SpikeId, "Полигон", SpikeScene),
                Definition(FlatId, "Заготовка", FlatScene),
            });
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            AssetDatabase.SaveAssets();

            return catalog;
        }

        private static void CreateSpikeMap()
        {
            Scene scene = NewMapScene();
            PlaygroundTools.ApplyLighting();
            PlaygroundTools.CreateObstacles();
            PickupTools.PlaceSpikePickups();
            CreateCapturePoint(SpikeCapturePoint);
            Transform[] spawns = CreateSpawns(SpikeSpawns, new[] { 0f, 0f });
            SaveMap(scene, SpikeId, SpikeScene, spawns, new Vector3(0f, 10f, 0f), new Vector3(60f, 40f, 60f));
        }

        // A closed 40 x 40 m box with the point in the middle: proves that a second map loads and plays.
        private static void CreateFlatMap()
        {
            Scene scene = NewMapScene();
            PlaygroundTools.ApplyLighting();
            float size = FlatHalfSize * 2f;
            Vector3 floorSize = new Vector3(size, 1f, size);
            PlaygroundTools.Block("FlatFloor", new Vector3(0f, -0.5f, 0f), floorSize, 0f, FlatFloorColor);
            CreateFlatWalls(size);
            PickupTools.PlaceItems(
                new[] { new Vector3(-12f, ItemHeight, 0f), new Vector3(12f, ItemHeight, 0f) },
                new[] { new Vector3(0f, ItemHeight, -8f), new Vector3(0f, ItemHeight, 8f) });
            CreateCapturePoint(new Vector3(0f, 0.01f, 0f));
            Vector3 opposite = new Vector3(FlatSpawn.x, FlatSpawn.y, -FlatSpawn.z);
            Transform[] spawns = CreateSpawns(new[] { FlatSpawn, opposite }, new[] { 0f, 180f });
            Vector3 boundary = new Vector3(size + 4f, 40f, size + 4f);
            SaveMap(scene, FlatId, FlatScene, spawns, new Vector3(0f, 10f, 0f), boundary);
        }

        private static void CreateFlatWalls(float size)
        {
            float half = size * 0.5f;
            float y = FlatWallHeight * 0.5f;
            Vector3 alongX = new Vector3(size, FlatWallHeight, FlatWallThickness);
            Vector3 alongZ = new Vector3(FlatWallThickness, FlatWallHeight, size);
            PlaygroundTools.Block("WallNorth", new Vector3(0f, y, half), alongX, 0f, FlatWallColor, isWallRun: true);
            PlaygroundTools.Block("WallSouth", new Vector3(0f, y, -half), alongX, 0f, FlatWallColor, isWallRun: true);
            PlaygroundTools.Block("WallEast", new Vector3(half, y, 0f), alongZ, 0f, FlatWallColor, isWallRun: true);
            PlaygroundTools.Block("WallWest", new Vector3(-half, y, 0f), alongZ, 0f, FlatWallColor, isWallRun: true);
        }

        private static Scene NewMapScene()
        {
            if (!AssetDatabase.IsValidFolder(MapFolder))
                AssetDatabase.CreateFolder("Assets/Game/Scenes", "Maps");

            return EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        /// <summary>Everything built so far goes under the MapComponent root, so the collision hash sees it.</summary>
        private static void SaveMap(
            Scene scene,
            string id,
            string sceneName,
            Transform[] spawns,
            Vector3 boundsCenter,
            Vector3 boundsSize)
        {
            GameObject root = new GameObject("Map", typeof(MapComponent));

            foreach (GameObject other in scene.GetRootGameObjects())
            {
                if (other != root)
                    other.transform.SetParent(root.transform, true);
            }

            SerializedObject fields = new SerializedObject(root.GetComponent<MapComponent>());
            fields.FindProperty("mapId").stringValue = id;
            fields.FindProperty("boundsCenter").vector3Value = boundsCenter;
            fields.FindProperty("boundsSize").vector3Value = boundsSize;
            SerializedProperty spawnList = fields.FindProperty("spawns");
            spawnList.arraySize = spawns.Length;

            for (int i = 0; i < spawns.Length; i++)
                spawnList.GetArrayElementAtIndex(i).objectReferenceValue = spawns[i];

            fields.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, $"{MapFolder}/{sceneName}.unity");
        }

        private static Transform[] CreateSpawns(Vector3[] positions, float[] yaws)
        {
            Transform parent = new GameObject("Spawns").transform;
            Transform[] spawns = new Transform[positions.Length];

            for (int i = 0; i < positions.Length; i++)
            {
                GameObject point = new GameObject("Spawn" + i);
                point.transform.SetParent(parent, false);
                point.transform.SetPositionAndRotation(positions[i], Quaternion.Euler(0f, yaws[i], 0f));
                spawns[i] = point.transform;
            }

            return spawns;
        }

        // A flat disc without a collider marks the zone; the zone itself is CapturePointComponent's cylinder.
        private static void CreateCapturePoint(Vector3 position)
        {
            GameObject point = new GameObject("CapturePoint", typeof(CapturePointComponent));
            point.transform.position = position;

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.name = "Zone";
            disc.transform.SetParent(point.transform, false);
            disc.transform.localScale = new Vector3(CaptureDiscDiameter, CaptureDiscThickness, CaptureDiscDiameter);
            disc.GetComponent<Renderer>().sharedMaterial = PlaygroundTools.ColorMaterial("CapturePoint", CaptureColor);
        }

        private static MapDefinition Definition(string id, string displayName, string sceneName) =>
            new MapDefinition { Id = id, DisplayName = displayName, SceneAddress = sceneName };

        private static void RegisterInAddressables()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            AddressableAssetGroup group = settings.FindGroup(GroupName);

            if (group == null)
            {
                group = settings.CreateGroup(
                    GroupName,
                    false,
                    false,
                    true,
                    new List<AddressableAssetGroupSchema>(),
                    typeof(BundledAssetGroupSchema),
                    typeof(ContentUpdateGroupSchema));
            }

            foreach (MapDefinition map in LoadOrCreateCatalog().Maps)
            {
                string guid = AssetDatabase.AssetPathToGUID($"{MapFolder}/{map.SceneAddress}.unity");

                if (string.IsNullOrEmpty(guid))
                {
                    Debug.LogError("Maps: no scene for " + map.Id);
                    continue;
                }

                AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group);
                entry.address = map.SceneAddress;
                entry.SetLabel(MapLabel, true, true);
            }

            AssetDatabase.SaveAssets();
        }
    }
}
