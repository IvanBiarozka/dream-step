using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DreamDuelArena.Editor
{
    [InitializeOnLoad]
    public static class BootstrapPlayMode
    {
        public const string ScenePath = "Assets/Game/Content/Scenes/Bootstrap/Bootstrap.unity";
        static BootstrapPlayMode()
        {
            if (UnityEngine.Application.isBatchMode) return;
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
        }
    }
}
