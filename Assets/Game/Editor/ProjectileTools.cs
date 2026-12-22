using UnityEngine;
using UnityEditor;

namespace DreamDuelArena.Editor
{
    /// <summary>Builds the shuriken view prefab: a flat disc with two crossed blades and no colliders.</summary>
    public static class ProjectileTools
    {
        public const string ShurikenPrefabPath = "Assets/Game/Presentation/Projectiles/Shuriken.prefab";

        private const float DiscDiameter = 0.18f;
        private const float BladeLength = 0.4f;
        private const float BladeWidth = 0.06f;
        private const float Thickness = 0.015f;
        private const float BladeAngle = 45f;

        /// <summary>The saved prefab, built only when missing, so regenerating a scene leaves it unchanged.</summary>
        public static GameObject LoadOrCreateShurikenPrefab()
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShurikenPrefabPath);

            return prefab != null ? prefab : CreateShurikenPrefab();
        }

        [MenuItem("Tools/Dream Duel Arena/Create Shuriken Prefab")]
        public static GameObject CreateShurikenPrefab()
        {
            GameObject root = new GameObject("Shuriken");
            AddPart(PrimitiveType.Cylinder, root.transform, new Vector3(DiscDiameter, Thickness, DiscDiameter), 0f);
            AddPart(PrimitiveType.Cube, root.transform, new Vector3(BladeLength, Thickness, BladeWidth), BladeAngle);
            AddPart(PrimitiveType.Cube, root.transform, new Vector3(BladeLength, Thickness, BladeWidth), -BladeAngle);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ShurikenPrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            return prefab;
        }

        // A view must never block a physics query, so every part loses its collider.
        private static void AddPart(PrimitiveType shape, Transform parent, Vector3 size, float yaw)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            part.transform.localScale = size;
        }
    }
}
