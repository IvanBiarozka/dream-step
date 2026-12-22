using UnityEngine;
using DreamDuelArena.Gameplay.Pickups;
using UnityEditor;

namespace DreamDuelArena.Editor
{
    /// <summary>Builds the medkit and shuriken point prefabs and places them on the spike map.</summary>
    public static class PickupTools
    {
        public const string MedkitPrefabPath = "Assets/Game/Gameplay/Pickups/HealthPickup.prefab";
        public const string AmmoPrefabPath = "Assets/Game/Gameplay/Pickups/AmmoPickup.prefab";

        private const int ShurikensPerPoint = 2;
        private const float ItemHeight = 0.5f;
        private const float MedkitSize = 0.45f;
        private const float ShurikenScale = 1.6f;
        private const float ShurikenSpacing = 0.12f;

        private static readonly Color MedkitColor = new Color(0.2f, 0.85f, 0.35f);

        // Two medkits and three shuriken points away from the spawns, the walls and the dash barrier.
        private static readonly Vector3[] MedkitPositions =
        {
            new Vector3(-6f, ItemHeight, -8f),
            new Vector3(10f, ItemHeight, -10f),
        };

        private static readonly Vector3[] AmmoPositions =
        {
            new Vector3(-10f, ItemHeight, 0f),
            new Vector3(0f, ItemHeight, -12f),
            new Vector3(12f, ItemHeight, -2f),
        };

        public static void PlaceSpikePickups() => PlaceItems(MedkitPositions, AmmoPositions);

        /// <summary>Medkits and shuriken points (two shurikens each) at these places, under one "Pickups".</summary>
        public static void PlaceItems(Vector3[] medkits, Vector3[] ammoPoints)
        {
            GameObject medkit = AssetDatabase.LoadAssetAtPath<GameObject>(MedkitPrefabPath);
            GameObject ammo = AssetDatabase.LoadAssetAtPath<GameObject>(AmmoPrefabPath);

            // Built only when missing, so regenerating the scene leaves the prefabs unchanged.
            if (medkit == null)
                medkit = CreateMedkitPrefab();

            if (ammo == null)
                ammo = CreateAmmoPrefab();

            Transform parent = new GameObject("Pickups").transform;

            for (int i = 0; i < medkits.Length; i++)
                Place(medkit, parent, medkits[i]);

            for (int i = 0; i < ammoPoints.Length; i++)
                Place(ammo, parent, ammoPoints[i]);
        }

        private static GameObject CreateMedkitPrefab()
        {
            GameObject root = new GameObject("HealthPickup");
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.name = "Medkit";
            box.transform.SetParent(root.transform, false);
            box.transform.localScale = Vector3.one * MedkitSize;
            box.GetComponent<Renderer>().sharedMaterial = PlaygroundTools.ColorMaterial("Medkit", MedkitColor);

            return Save(root, PickupKind.Medkit, new[] { box }, MedkitPrefabPath);
        }

        private static GameObject CreateAmmoPrefab()
        {
            GameObject root = new GameObject("AmmoPickup");
            GameObject shuriken = ProjectileTools.LoadOrCreateShurikenPrefab();
            GameObject[] items = new GameObject[ShurikensPerPoint];

            for (int i = 0; i < items.Length; i++)
            {
                GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(shuriken, root.transform);
                item.transform.localPosition = Vector3.up * (i * ShurikenSpacing);
                item.transform.localScale = Vector3.one * ShurikenScale;
                items[i] = item;
            }

            return Save(root, PickupKind.Shurikens, items, AmmoPrefabPath);
        }

        private static GameObject Save(GameObject root, PickupKind kind, GameObject[] items, string path)
        {
            PickupComponent pickup = root.AddComponent<PickupComponent>();
            SerializedObject fields = new SerializedObject(pickup);
            fields.FindProperty("kind").enumValueIndex = (int)kind;
            SerializedProperty list = fields.FindProperty("items");
            list.arraySize = items.Length;

            for (int i = 0; i < items.Length; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];

            fields.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            return prefab;
        }

        private static void Place(GameObject prefab, Transform parent, Vector3 position)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.position = position;
        }
    }
}
