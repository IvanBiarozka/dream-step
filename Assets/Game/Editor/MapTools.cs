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
    /// its geometry, items, capture point and test routes under it, registered in the Addressables group "Maps"
    /// under its scene name. The duel maps "Кольцо" and "Каньоны" and the training room are greybox built by
    /// DuelMapLayouts; "Полигон" is the old test ground the scripted network runs use. Content is built before
    /// every player build.
    /// </summary>
    public static class MapTools
    {
        public const string MapFolder = "Assets/Game/Scenes/Maps";
        public const string CatalogPath = MapFolder + "/MapCatalog.asset";
        public const string RingId = "ring";
        public const string CanyonsId = "canyons";
        public const string TrainingId = "training";
        public const string SpikeId = "spike";

        private const string GroupName = "Maps";
        private const string MapLabel = "map";
        private const float SpawnHeight = 0.03f;
        private const float CaptureDiscThickness = 0.02f;
        private const float SpikeCaptureRadius = 2.5f;

        // Next to the wall-run wall for odd owner ids (the wall bot of the prediction run) and in open floor.
        private static readonly Vector3[] SpikeSpawns =
        {
            new Vector3(0f, SpawnHeight, -4f),
            new Vector3(15.37f, SpawnHeight, -6f),
        };

        private static readonly Vector3 SpikeCapturePoint = new Vector3(4f, 0.01f, -10f);
        private static readonly Color CaptureColor = new Color(0.95f, 0.85f, 0.2f);

        private static readonly MapDefinition[] Definitions =
        {
            Definition(RingId, "Кольцо", "MapRing"),
            Definition(CanyonsId, "Каньоны", "MapCanyons"),
            Definition(TrainingId, "Тренировочная комната", "MapTraining"),
            Definition(SpikeId, "Полигон (тест)", "MapSpike"),
        };

        [MenuItem("Tools/Dream Duel Arena/Maps/Create Map Scenes")]
        public static void CreateMaps()
        {
            CreateLaidOutMap(RingId, DuelMapLayouts.BuildRing);
            CreateLaidOutMap(CanyonsId, DuelMapLayouts.BuildCanyons);
            CreateLaidOutMap(TrainingId, DuelMapLayouts.BuildTraining);
            CreateSpikeMap();
            WriteCatalog();
            RegisterInAddressables();
            Debug.Log($"Maps: created {Definitions.Length} map scenes");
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

            return existing != null ? existing : WriteCatalog();
        }

        /// <summary>The catalog is generated: the order sets the default (first) and the menu's cycle.</summary>
        private static MapCatalog WriteCatalog()
        {
            MapCatalog catalog = AssetDatabase.LoadAssetAtPath<MapCatalog>(CatalogPath);

            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<MapCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.Replace(Definitions);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();

            return catalog;
        }

        private static void CreateLaidOutMap(string id, System.Func<GreyboxBuilder, MapLayout> build)
        {
            MapDefinition map = Find(id);
            Scene scene = NewMapScene();
            PlaygroundTools.ApplyLighting();
            Transform geometry = new GameObject("Geometry").transform;
            MapLayout layout = build(new GreyboxBuilder(geometry, "Map" + id));
            PickupTools.PlaceItems(layout.Medkits, layout.Ammo);
            CreateCapturePoint(layout.CapturePoint, DuelMapLayouts.CaptureRadius);
            Transform[] spawns = CreateSpawns(layout.Spawns, layout.SpawnYaws);
            SaveMap(scene, map.Id, map.SceneAddress, spawns, new Vector3(0f, 10f, 0f), layout.BoundsSize);
        }

        private static void CreateSpikeMap()
        {
            MapDefinition map = Find(SpikeId);
            Scene scene = NewMapScene();
            PlaygroundTools.ApplyLighting();
            PlaygroundTools.CreateObstacles();
            PickupTools.PlaceSpikePickups();
            CreateCapturePoint(SpikeCapturePoint, SpikeCaptureRadius);
            Transform[] spawns = CreateSpawns(SpikeSpawns, new[] { 0f, 0f });
            SaveMap(scene, map.Id, map.SceneAddress, spawns, new Vector3(0f, 10f, 0f), new Vector3(60f, 40f, 60f));
        }

        private static MapDefinition Find(string id)
        {
            foreach (MapDefinition map in Definitions)
            {
                if (map.Id == id)
                    return map;
            }

            throw new System.ArgumentException("Unknown map " + id);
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
        private static void CreateCapturePoint(Vector3 position, float radius)
        {
            GameObject point = new GameObject("CapturePoint", typeof(CapturePointComponent));
            point.transform.position = position;
            SerializedObject fields = new SerializedObject(point.GetComponent<CapturePointComponent>());
            fields.FindProperty("radius").floatValue = radius;
            fields.ApplyModifiedPropertiesWithoutUndo();

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.name = "Zone";
            disc.transform.SetParent(point.transform, false);
            disc.transform.localScale = new Vector3(radius * 2f, CaptureDiscThickness, radius * 2f);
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
