using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;

/// <summary>Creates drag-and-drop AR prefabs from Member 4's five placement models.</summary>
public static class Member4ARPrefabBuilder
{
    private const string PrefabFolder = "Assets/Prefabs/Member4_AR";
    private const string ArScenePath = "Assets/AR/Scenes/AR_Dev.unity";
    private const float PlacementModelScale = 0.78f;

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
                    instance.transform.localScale = Vector3.one * PlacementModelScale;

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

    [MenuItem("IoT Siege/Configure Shared AR Placement")]
    public static void ConfigureSharedPlacement()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Stop Play Mode first", "Exit Play Mode before configuring AR placement.", "OK");
            return;
        }

        var previousSetup = EditorSceneManager.GetSceneManagerSetup();
        var scene = EditorSceneManager.OpenScene(ArScenePath, OpenSceneMode.Additive);
        var marker = FindRootObject(scene, "MarkerRoot");
        if (marker == null)
        {
            EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
            EditorUtility.DisplayDialog("AR placement setup failed", "MarkerRoot was not found in the AR development scene.", "OK");
            return;
        }

        var placement = FindPreferredComponent<PlacementManager>(scene, marker);
        if (placement == null) placement = marker.AddComponent<PlacementManager>();
        RemoveOtherComponents<PlacementManager>(scene, placement);

        var devicePlacer = FindPreferredComponent<DevicePlacer>(scene, marker);
        if (devicePlacer == null) devicePlacer = marker.AddComponent<DevicePlacer>();
        RemoveOtherComponents<DevicePlacer>(scene, devicePlacer);

        var raycast = FindComponent<ARRaycastManager>(scene);
        var placementObject = new SerializedObject(placement);
        placementObject.FindProperty("root").objectReferenceValue = marker.transform;
        placementObject.FindProperty("gameServer").objectReferenceValue = null;
        var bindings = placementObject.FindProperty("devicePrefabs");
        var ids = new[] { "router", "camera", "plug", "speaker" };
        var paths = new[]
        {
            PrefabFolder + "/Router_Device.prefab",
            PrefabFolder + "/IP_Camera.prefab",
            PrefabFolder + "/Smart_Plug.prefab",
            PrefabFolder + "/Smart_Speaker.prefab"
        };
        bindings.arraySize = ids.Length;
        for (var i = 0; i < ids.Length; i++)
        {
            var entry = bindings.GetArrayElementAtIndex(i);
            entry.FindPropertyRelative("deviceId").stringValue = ids[i];
            entry.FindPropertyRelative("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(paths[i]);
        }
        placementObject.ApplyModifiedPropertiesWithoutUndo();

        var placerObject = new SerializedObject(devicePlacer);
        placerObject.FindProperty("raycastManager").objectReferenceValue = raycast;
        placerObject.FindProperty("placement").objectReferenceValue = placement;
        placerObject.FindProperty("currentDeviceId").stringValue = "router";
        placerObject.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
        Debug.Log("Configured shared AR placement in " + ArScenePath + ". Select router, camera, plug, or speaker through DevicePlacer.SelectDevice; Blue placements now post to the match server.");
        EditorUtility.DisplayDialog("AR placement configured", "The AR development scene now uses the smaller Member 4 device models and shares Blue placements through the game server.", "OK");
    }

    private static GameObject FindRootObject(Scene scene, string objectName)
    {
        foreach (var root in scene.GetRootGameObjects())
            if (root.name == objectName) return root;
        return null;
    }

    private static T FindComponent<T>(Scene scene) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            var found = root.GetComponentInChildren<T>(true);
            if (found != null) return found;
        }
        return null;
    }

    private static T FindPreferredComponent<T>(Scene scene, GameObject marker) where T : Component
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var component in root.GetComponentsInChildren<T>(true))
                if (component.gameObject != marker) return component;
        }
        return marker.GetComponent<T>();
    }

    private static void RemoveOtherComponents<T>(Scene scene, T keep) where T : Component
    {
        var extras = new List<T>();
        foreach (var root in scene.GetRootGameObjects())
            foreach (var component in root.GetComponentsInChildren<T>(true))
                if (component != keep) extras.Add(component);

        foreach (var component in extras)
            Object.DestroyImmediate(component, true);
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
