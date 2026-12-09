using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds a non-gameplay gallery for Member 4 models and their imported clips.</summary>
public static class Member4ShowcaseBuilder
{
    private const string ScenePath = "Assets/Scenes/Member4_Visual_Showcase.unity";
    private const string AnimationFolder = "Assets/Animations/Member4";

    private static readonly string[] ModelPaths =
    {
        "Assets/Models/Member4_AR/Router_Device.glb",
        "Assets/Models/Member4_AR/IP_Camera.glb",
        "Assets/Models/Member4_AR/Smart_Plug.glb",
        "Assets/Models/Member4_AR/Smart_Speaker.glb",
        "Assets/Models/Member4_AR/Port_House_Fortress.glb",
        "Assets/Models/Member4_Visuals/Scout_Drone.glb",
        "Assets/Models/Member4_Visuals/Drone_Swarm.glb",
        "Assets/Models/Member4_Visuals/Sapper_Bot.glb",
        "Assets/Models/Member4_Visuals/Shield_Dome.glb",
        "Assets/Models/Member4_Visuals/Firewall_Wall.glb",
        "Assets/Models/Member4_Visuals/Ghost_Reveal.glb",
        "Assets/Models/Member4_Visuals/Hidden_Clock.glb",
        "Assets/Models/Member4_Visuals/Hidden_Plant.glb",
        "Assets/Models/Member4_Visuals/Hidden_Book.glb",
        "Assets/Models/Member4_Visuals/Captured_Flag_VFX.glb"
    };

    [MenuItem("IoT Siege/Build Member 4 Visual Showcase")]
    public static void BuildShowcase()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.isDirty)
        {
            if (string.IsNullOrEmpty(activeScene.path))
            {
                EditorUtility.DisplayDialog("Save current scene first", "Save your current scene, then build the separate Member 4 showcase.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveScene(activeScene)) return;
        }

        EnsureFolder("Assets/Materials");
        EnsureFolder("Assets/Materials/Member4_Showcase");
        EnsureFolder("Assets/Animations");
        EnsureFolder(AnimationFolder);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var stage = new GameObject("Member 4 Showcase Stage");
        var cameraObject = new GameObject("Member 4 Showcase Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 8.1f;
        camera.backgroundColor = new Color(0.025f, 0.055f, 0.095f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.transform.position = new Vector3(0f, 13f, -20f);
        camera.transform.LookAt(new Vector3(0f, 1f, 0f));

        RenderSettings.ambientLight = new Color(0.34f, 0.42f, 0.53f);
        var lightObject = new GameObject("Member 4 Showcase Key Light");
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.35f;
        light.color = new Color(0.78f, 0.88f, 1f);
        light.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

        var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
        floor.name = "Navy Showcase Floor";
        floor.transform.SetParent(stage.transform, false);
        floor.transform.position = new Vector3(0f, -0.06f, 0f);
        floor.transform.localScale = new Vector3(2.2f, 1f, 1.45f);
        floor.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Showcase_Floor", new Color(0.035f, 0.075f, 0.12f));

        CreateText(stage.transform, "IOT SIEGE  /  MEMBER 04", new Vector3(0f, 3.55f, 7.1f), camera,
            new Color(0.72f, 0.87f, 1f), 66, 0.085f);
        CreateText(stage.transform, "DEVICES  •  RECON  •  DEFENSE  •  VISUAL EFFECTS", new Vector3(0f, 2.7f, 7.0f), camera,
            new Color(0.49f, 0.65f, 0.79f), 30, 0.065f);

        var blue = MakeMaterial("Showcase_Blue", new Color(0.06f, 0.31f, 0.52f));
        var red = MakeMaterial("Showcase_Red", new Color(0.47f, 0.10f, 0.16f));
        var cyan = MakeMaterial("Showcase_Cyan", new Color(0.10f, 0.48f, 0.57f));
        var white = new Color(0.88f, 0.94f, 1f);
        int loaded = 0;

        for (var index = 0; index < ModelPaths.Length; index++)
        {
            var path = ModelPaths[index];
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (source == null)
            {
                Debug.LogWarning("Member 4 showcase could not load imported GLB: " + path);
                continue;
            }

            var instance = PrefabUtility.InstantiatePrefab(source, scene) as GameObject;
            if (instance == null) instance = Object.Instantiate(source);
            instance.name = System.IO.Path.GetFileNameWithoutExtension(path);
            instance.transform.SetParent(stage.transform, true);

            var column = index % 5;
            var row = index / 5;
            var x = (column - 2) * 4.05f;
            var z = 4.2f - row * 4.2f;
            instance.transform.position = new Vector3(x, 0f, z);
            FitInShowcaseCell(instance, 2.25f);
            var bounds = CalculateBounds(instance);
            instance.transform.position += Vector3.up * Mathf.Max(0f, 0.10f - bounds.min.y);

            var isAttack = path.Contains("Drone") || path.Contains("Sapper");
            var isDefense = path.Contains("Shield") || path.Contains("Firewall");
            var accent = isAttack ? red : isDefense ? blue : cyan;
            CreatePedestal(stage.transform, x, z, accent, blue);
            CreateText(stage.transform, instance.name.Replace('_', ' '), new Vector3(x, 0.42f, z - 1.55f), camera,
                white, 44, 0.105f);
            AttachImportedAnimation(instance, path);
            loaded++;
        }

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Built Member 4 visual showcase with " + loaded + " imported models at " + ScenePath);
    }

    private static void AttachImportedAnimation(GameObject instance, string assetPath)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(assetPath)
            .OfType<AnimationClip>()
            .Where(clip => clip != null && clip.length > 0.01f)
            .ToArray();
        if (clips.Length == 0) return;

        var animator = instance.GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            var controllerPath = AnimationFolder + "/" + instance.name + "_Showcase.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
                var machine = controller.layers[0].stateMachine;
                var state = machine.AddState("Loop " + clips[0].name);
                state.motion = clips[0];
                machine.defaultState = state;
            }
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            EditorUtility.SetDirty(animator);
            return;
        }

        var legacyAnimation = instance.GetComponentInChildren<Animation>(true);
        if (legacyAnimation == null) legacyAnimation = instance.AddComponent<Animation>();
        foreach (var clip in clips) legacyAnimation.AddClip(clip, clip.name);
        legacyAnimation.clip = clips[0];
        legacyAnimation.wrapMode = WrapMode.Loop;
        legacyAnimation.playAutomatically = true;
        EditorUtility.SetDirty(legacyAnimation);
    }

    private static void FitInShowcaseCell(GameObject instance, float maxDimension)
    {
        var bounds = CalculateBounds(instance);
        var size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (size > 0.001f) instance.transform.localScale *= Mathf.Clamp(maxDimension / size, 0.78f, 1.28f);
    }

    private static Bounds CalculateBounds(GameObject instance)
    {
        var renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(instance.transform.position, Vector3.one);
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void CreatePedestal(Transform parent, float x, float z, Material accent, Material body)
    {
        var bodyObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bodyObject.name = "Blue / Red pedestal";
        bodyObject.transform.SetParent(parent, false);
        bodyObject.transform.position = new Vector3(x, -0.12f, z);
        bodyObject.transform.localScale = new Vector3(1.65f, 0.13f, 1.65f);
        bodyObject.GetComponent<Renderer>().sharedMaterial = body;

        var rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rim.name = "Team accent rim";
        rim.transform.SetParent(parent, false);
        rim.transform.position = new Vector3(x, 0.015f, z);
        rim.transform.localScale = new Vector3(1.72f, 0.025f, 1.72f);
        rim.GetComponent<Renderer>().sharedMaterial = accent;
    }

    private static void CreateText(Transform parent, string value, Vector3 position, Camera camera, Color color, int fontSize, float characterSize)
    {
        var textObject = new GameObject("Label / " + value);
        textObject.transform.SetParent(parent, false);
        textObject.transform.position = position;
        // TextMesh glyph faces local -Z, so its local +Z must point away from the camera.
        textObject.transform.rotation = Quaternion.LookRotation(position - camera.transform.position, Vector3.up);
        var text = textObject.AddComponent<TextMesh>();
        text.text = value;
        text.fontSize = fontSize;
        text.characterSize = characterSize;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
    }

    private static Material MakeMaterial(string name, Color color)
    {
        var path = "Assets/Materials/Member4_Showcase/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
        material = new Material(shader) { name = name, color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
        var folder = System.IO.Path.GetFileName(path);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        if (!string.IsNullOrEmpty(parent)) AssetDatabase.CreateFolder(parent, folder);
    }
}
