using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class OpenPuzzle
{
    const string ScenePath = "Assets/RotateCarve/RotateCarve.unity";

    [InitializeOnLoadMethod]
    static void OnFirstImport()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SessionState.GetBool("RotateCarve.SceneChecked", false)) return;
        SessionState.SetBool("RotateCarve.SceneChecked", true);
        EditorApplication.delayCall += () =>
        {
            var scene = SceneManager.GetActiveScene();
            if (SceneManager.sceneCount == 1 && scene.isLoaded && !scene.isDirty &&
                string.IsNullOrEmpty(scene.path) && AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath))
                EditorSceneManager.OpenScene(ScenePath);
        };
    }
}
