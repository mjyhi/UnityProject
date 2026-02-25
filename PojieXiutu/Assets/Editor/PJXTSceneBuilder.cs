using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public static class PJXTSceneBuilder
{
    [MenuItem("PJXT/Build UI Into Scene")]
    private static void BuildUI()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("PJXT: Run in Edit Mode only.");
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded)
        {
            Debug.LogWarning("PJXT: No loaded scene.");
            return;
        }

        RemoveExistingUi();

        if (Object.FindObjectOfType<GameRoot>() == null)
        {
            var root = new GameObject("GameRoot");
            root.AddComponent<GameRoot>();
        }

        UIBuilder.BuildOrGet();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("PJXT: UI baked into scene and saved.");
    }

    [MenuItem("PJXT/Save UIRoot As Prefab")]
    private static void SaveUiPrefab()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("PJXT: Run in Edit Mode only.");
            return;
        }

        var hud = Object.FindObjectOfType<UIHud>(true);
        if (hud == null)
        {
            Debug.LogWarning("PJXT: 未找到 UIHud（UIRoot）。");
            return;
        }

        var resourcesPath = "Assets/Resources";
        if (!Directory.Exists(resourcesPath))
        {
            Directory.CreateDirectory(resourcesPath);
        }

        var prefabPath = Path.Combine(resourcesPath, "PJXT_UIRoot.prefab");
        PrefabUtility.SaveAsPrefabAssetAndConnect(hud.gameObject, prefabPath, InteractionMode.UserAction);
        Debug.Log("PJXT: 已保存 UIRoot Prefab -> Assets/Resources/PJXT_UIRoot.prefab");
    }

    [MenuItem("PJXT/Ensure UI Features")]
    private static void EnsureUiFeatures()
    {
        if (Application.isPlaying)
        {
            Debug.LogWarning("PJXT: Run in Edit Mode only.");
            return;
        }

        var scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded)
        {
            Debug.LogWarning("PJXT: No loaded scene.");
            return;
        }

        var hud = Object.FindObjectOfType<UIHud>(true);
        if (hud == null)
        {
            Debug.LogWarning("PJXT: 未找到 UIHud（UIRoot）。");
            return;
        }

        UIBuilder.BuildOrGet();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("PJXT: UI 功能已确保并保存。");
    }

    private static void RemoveExistingUi()
    {
        var huds = Object.FindObjectsOfType<UIHud>(true);
        foreach (var hud in huds)
        {
            Undo.DestroyObjectImmediate(hud.gameObject);
        }
    }
}
