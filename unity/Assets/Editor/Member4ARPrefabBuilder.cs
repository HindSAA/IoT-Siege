using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Creates drag-and-drop AR prefabs from Member 4's five placement models.</summary>
public static class Member4ARPrefabBuilder
{
    private const string PrefabFolder = "Assets/Prefabs/Member4_AR";

    private static readonly string[] ModelPaths =
    {
        "Assets/Models/Member4_AR/Router_Device.glb",
        "Assets/Models/Member4_AR/IP_Camera.glb",
        "Assets/Models/Member4_AR/Smart_Plug.glb",
        "Assets/Models/Member4_AR/Smart_Speaker.glb",
        "Assets/Models/Member4_AR/Port_House_Fortress.glb"
    };

    [MenuItem("IoT Siege/Build Member 4 AR Prefabs")]
    public static void BuildPrefabs()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Stop Play Mode first", "Exit Play Mode before generating the Member 4 AR prefabs.", "OK");
            return;
        }

        EnsureFolder("Assets/Prefabs");
        EnsureFolder(PrefabFolder);

        var originalScene = SceneManager.GetActiveScene();
        var stagingScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var created = 0;
        var missing = new List<string>();

        try
        {
            foreach (var modelPath in ModelPaths)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (source == null)
                {
                    missing.Add(modelPath);
                    continue;
                }

                GameObject instance = null;
                try
                {
                    instance = PrefabUtility.InstantiatePrefab(source, stagingScene) as GameObject;
                    if (instance == null) instance = Object.Instantiate(source);

                    instance.name = Path.GetFileNameWithoutExtension(modelPath);
                    instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    instance.transform.localScale = Vector3.one;

                    var prefabPath = PrefabFolder + "/" + instance.name + ".prefab";
                    bool success;
                    PrefabUtility.SaveAsPrefabAsset(instance, prefabPath, out success);
                    if (success) created++;
                    else missing.Add("Could not save " + prefabPath);
                }
                finally
                {
                    if (instance != null) Object.DestroyImmediate(instance);
                }
            }
        }
        finally
        {
            if (originalScene.IsValid() && originalScene.isLoaded)
                SceneManager.SetActiveScene(originalScene);
            EditorSceneManager.CloseScene(stagingScene, true);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        var summary = "Created or updated " + created + " of " + ModelPaths.Length + " AR prefabs in " + PrefabFolder + ".";
        if (missing.Count > 0) summary += " Check the Console for missing assets.";
        Debug.Log("Member 4 AR prefab build: " + summary);
        EditorUtility.DisplayDialog("Member 4 AR prefabs", summary, "OK");

        foreach (var item in missing) Debug.LogError("Member 4 AR prefab builder: " + item);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
        var folder = Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        if (!string.IsNullOrEmpty(parent)) AssetDatabase.CreateFolder(parent, folder);
    }
}
