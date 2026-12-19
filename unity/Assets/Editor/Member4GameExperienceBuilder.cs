using System.IO;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Builds a separate, presentation-ready 3D arena and visual-only HUD for Member 4.
/// Gameplay state, network actions, and AR placement remain owned by the other team members.
/// </summary>
public static class Member4GameExperienceBuilder
{
    private const string ScenePath = "Assets/Scenes/Member4_Realistic_Game_Experience.unity";
    private const string MaterialFolder = "Assets/Materials/Member4_Game_Experience";
    private const string AnimationFolder = "Assets/Animations/Member4";
    private static Sprite uiSprite;
    private static TMP_FontAsset uiFont;

    private sealed class ShowcaseModel
    {
        public string path;
        public string name;
        public Vector3 position;
        public float size;
        public float yaw;
        public Color team;
        public bool elevated;
    }

    private static readonly ShowcaseModel[] Models =
    {
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Port_House_Fortress.glb", name = "PORT HOUSE", position = new Vector3(0, 0, 6.2f), size = 7.0f, team = new Color(0.13f, 0.72f, 1f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Router_Device.glb", name = "ROUTER", position = new Vector3(-8.4f, 0, -1.2f), size = 3.0f, yaw = -10, team = new Color(0.13f, 0.72f, 1f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/IP_Camera.glb", name = "IP CAMERA", position = new Vector3(-4.1f, 0, -1.4f), size = 2.7f, yaw = 168, team = new Color(0.13f, 0.72f, 1f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Smart_Plug.glb", name = "SMART PLUG", position = new Vector3(1.1f, 0, -1.2f), size = 2.4f, yaw = 8, team = new Color(0.13f, 0.72f, 1f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Smart_Speaker.glb", name = "SMART SPEAKER", position = new Vector3(6.4f, 0, -1.2f), size = 2.7f, yaw = 8, team = new Color(0.13f, 0.72f, 1f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Scout_Drone.glb", name = "SCOUT DRONE", position = new Vector3(-7.0f, 4.1f, 5.6f), size = 3.1f, yaw = -25, team = new Color(0.13f, 0.72f, 1f), elevated = true },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Drone_Swarm.glb", name = "DRONE SWARM", position = new Vector3(7.0f, 4.4f, 5.5f), size = 3.5f, yaw = 18, team = new Color(1f, 0.23f, 0.34f), elevated = true },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Sapper_Bot.glb", name = "SAPPER BOT", position = new Vector3(5.7f, 0, 9.5f), size = 2.7f, yaw = -18, team = new Color(1f, 0.23f, 0.34f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Shield_Dome.glb", name = "SHIELD DOME", position = new Vector3(-4.7f, 0.1f, 6.0f), size = 5.2f, team = new Color(0.13f, 0.72f, 1f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Firewall_Wall.glb", name = "FIREWALL", position = new Vector3(-9.0f, 0, 7.2f), size = 4.4f, yaw = 12, team = new Color(0.13f, 0.72f, 1f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Ghost_Reveal.glb", name = "GHOST REVEAL", position = new Vector3(-10.3f, 0, 2.4f), size = 2.3f, team = new Color(0.16f, 0.9f, 1f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Hidden_Clock.glb", name = "HIDDEN CLOCK", position = new Vector3(-8.2f, 0, -6.2f), size = 2.2f, yaw = -12, team = new Color(0.97f, 0.65f, 0.27f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Hidden_Plant.glb", name = "HIDDEN PLANT", position = new Vector3(-2.9f, 0, -5.4f), size = 2.5f, team = new Color(0.97f, 0.65f, 0.27f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Hidden_Book.glb", name = "HIDDEN BOOK", position = new Vector3(2.5f, 0, -5.4f), size = 2.2f, yaw = 9, team = new Color(0.97f, 0.65f, 0.27f) },
        new ShowcaseModel { path = "Assets/Models/Member4_Realistic/Captured_Flag_VFX.glb", name = "CAPTURED FLAG", position = new Vector3(8.1f, 0, -5.7f), size = 2.9f, team = new Color(1f, 0.23f, 0.34f) }
    };

    [MenuItem("IoT Siege/Build Member 4 Game Experience")]
    public static void Build()
    {
        var activeScene = SceneManager.GetActiveScene();
        if (activeScene.isDirty && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // Import newly generated or restored GLBs before loading their GameObject assets below.
        AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);
        EnsureFolder("Assets/Animations");
        EnsureFolder(AnimationFolder);
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("IoT Siege | Night Operations Arena");
        SetupRenderSettings();
        CreateArena(root.transform);
        CreateModels(root.transform, scene);
        CreateWorldLighting(root.transform);
        CreateCamera(root.transform);
        CreateGameHud();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Built Member 4 realistic game experience with 15 detailed models and a visual HUD at " + ScenePath);
        EditorUtility.DisplayDialog("Member 4 realistic scene ready", "The upgraded arena and visual HUD are open in a separate scene. The original showcase and AR prefabs are unchanged.", "OK");
    }

    private static void SetupRenderSettings()
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Hex("25384F");
        RenderSettings.ambientEquatorColor = Hex("101B2B");
        RenderSettings.ambientGroundColor = Hex("060B13");
        RenderSettings.reflectionIntensity = 0.45f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = Hex("0A1422");
        RenderSettings.fogStartDistance = 34f;
        RenderSettings.fogEndDistance = 78f;
    }

    private static void CreateArena(Transform parent)
    {
        var arena = new GameObject("01 | Modular command arena").transform;
        arena.SetParent(parent, false);
        var floor = Mat("Obsidian composite", "182433", 0.72f, 0.55f);
        var panel = Mat("Deck panels", "202F40", 0.48f, 0.42f);
        var steel = Mat("Brushed titanium", "48586A", 0.8f, 0.72f);
        var dark = Mat("Rack graphite", "0D1724", 0.62f, 0.58f);
        var cyan = Mat("Cyan light strips", "36DFFF", 0.25f, 0.4f, "36DFFF", 1.4f);
        var blue = Mat("Defender blue", "168BFF", 0.34f, 0.48f, "168BFF", 0.85f);
        var red = Mat("Attacker crimson", "F0445C", 0.32f, 0.4f, "F0445C", 0.85f);
        var amber = Mat("Alert amber", "FFB64B", 0.25f, 0.45f, "FFB64B", 0.7f);

        Cube(arena, "Armored floating deck", new Vector3(0, -0.48f, 1.5f), new Vector3(34, 0.72f, 25), floor);
        Cube(arena, "Lower deck lip", new Vector3(0, -0.95f, 1.5f), new Vector3(35, 0.22f, 26), dark);
        Cube(arena, "Deck front cyan tracer", new Vector3(0, -0.03f, -10.98f), new Vector3(33.4f, 0.045f, 0.035f), cyan);
        Cube(arena, "Deck left tracer", new Vector3(-16.92f, -0.03f, 1.5f), new Vector3(0.035f, 0.045f, 24.0f), blue);
        Cube(arena, "Deck right tracer", new Vector3(16.92f, -0.03f, 1.5f), new Vector3(0.035f, 0.045f, 24.0f), red);

        for (var x = -15; x <= 15; x += 3)
            Cube(arena, "Deck seam", new Vector3(x, -0.105f, 1.4f), new Vector3(0.025f, 0.008f, 22.7f), steel);
        for (var z = -9; z <= 12; z += 3)
            Cube(arena, "Deck seam", new Vector3(0, -0.105f, z + 1.5f), new Vector3(32.4f, 0.008f, 0.025f), steel);

        for (var i = -14; i <= 14; i += 2)
        {
            Cube(arena, "Inset deck tile", new Vector3(i, -0.086f, 1.4f), new Vector3(1.78f, 0.018f, 21.8f), panel);
        }

        // A real, layered threshold gives the model stage a readable game-world focal point.
        Cube(arena, "Fortress approach | lower plinth", new Vector3(0, -0.02f, 6.1f), new Vector3(13.6f, 0.32f, 9.8f), dark);
        Cube(arena, "Fortress approach | top plate", new Vector3(0, 0.16f, 6.1f), new Vector3(12.8f, 0.12f, 9.1f), steel);
        Cube(arena, "Fortress approach | inset", new Vector3(0, 0.23f, 6.1f), new Vector3(12.2f, 0.04f, 8.5f), floor);
        Cube(arena, "Approach cyan edge", new Vector3(0, 0.24f, 1.88f), new Vector3(11.8f, 0.045f, 0.055f), cyan);
        Cube(arena, "Approach defender lane", new Vector3(-6.1f, 0.25f, 6.0f), new Vector3(0.055f, 0.05f, 7.7f), blue);
        Cube(arena, "Approach attacker lane", new Vector3(6.1f, 0.25f, 6.0f), new Vector3(0.055f, 0.05f, 7.7f), red);

        CreatePortal(arena, steel, dark, cyan, blue);
        CreateServerRack(arena, new Vector3(-14.5f, 0, 7.2f), steel, dark, cyan, blue);
        CreateServerRack(arena, new Vector3(14.5f, 0, 7.2f), steel, dark, cyan, red);
        CreateServerRack(arena, new Vector3(-14.5f, 0, 2.8f), steel, dark, cyan, blue);
        CreateServerRack(arena, new Vector3(14.5f, 0, 2.8f), steel, dark, cyan, red);

        CreateShippingCrate(arena, new Vector3(-13.4f, 0, -5.2f), dark, steel, blue);
        CreateShippingCrate(arena, new Vector3(13.4f, 0, -5.5f), dark, steel, red);
        CreateShippingCrate(arena, new Vector3(-12.0f, 0, 10.4f), dark, steel, amber);
        CreateShippingCrate(arena, new Vector3(12.1f, 0, 10.7f), dark, steel, amber);

        // Short luminous floor marks read as tactical lanes, without obscuring the models.
        for (var i = 0; i < 5; i++)
        {
            var z = -8.6f + i * 1.05f;
            Cube(arena, "Blue tactical lane tick", new Vector3(-10.3f, -0.065f, z), new Vector3(2.0f, 0.02f, 0.045f), blue);
            Cube(arena, "Red tactical lane tick", new Vector3(10.3f, -0.065f, z), new Vector3(2.0f, 0.02f, 0.045f), red);
        }
    }

    private static void CreatePortal(Transform parent, Material steel, Material dark, Material cyan, Material blue)
    {
        var portal = new GameObject("Hangar portal | entry arch").transform;
        portal.SetParent(parent, false);
        Cube(portal, "Rear wall", new Vector3(0, 4.1f, 14.1f), new Vector3(32.5f, 8.4f, 0.55f), dark);
        Cube(portal, "Portal left pier", new Vector3(-8.5f, 4.2f, 12.7f), new Vector3(0.82f, 8.3f, 1.9f), steel);
        Cube(portal, "Portal right pier", new Vector3(8.5f, 4.2f, 12.7f), new Vector3(0.82f, 8.3f, 1.9f), steel);
        Cube(portal, "Portal header", new Vector3(0, 8.35f, 12.7f), new Vector3(17.8f, 0.85f, 1.9f), steel);
        Cube(portal, "Portal cyan signature", new Vector3(0, 7.84f, 11.7f), new Vector3(15.4f, 0.07f, 0.08f), cyan);
        Cube(portal, "Portal defender beacon", new Vector3(-8.48f, 8.9f, 12.7f), new Vector3(0.18f, 0.6f, 0.35f), blue);
        Cube(portal, "Portal defender inner light", new Vector3(-7.98f, 4.3f, 11.68f), new Vector3(0.06f, 7.1f, 0.07f), blue);
        Cube(portal, "Portal attacker inner light", new Vector3(7.98f, 4.3f, 11.68f), new Vector3(0.06f, 7.1f, 0.07f), Mat("Portal red light", "FF4963", 0.25f, 0.4f, "FF4963", 0.8f));
        for (var i = -3; i <= 3; i++)
            Cube(portal, "Portal wall panel", new Vector3(i * 4.4f, 4.0f, 13.77f), new Vector3(0.035f, 7.3f, 0.04f), steel);
    }

    private static void CreateServerRack(Transform parent, Vector3 position, Material steel, Material dark, Material cyan, Material team)
    {
        var rack = new GameObject("Server rack | " + position.x.ToString("0")).transform;
        rack.SetParent(parent, false);
        rack.position = position;
        Cube(rack, "Rack chassis", Vector3.up * 1.65f, new Vector3(1.75f, 3.3f, 1.45f), dark);
        Cube(rack, "Front inset", new Vector3(0, 1.65f, -0.745f), new Vector3(1.45f, 3.0f, 0.055f), Mat("Rack front", "111E2B", 0.42f, 0.5f));
        Cube(rack, "Left rail", new Vector3(-0.68f, 1.65f, -0.80f), new Vector3(0.06f, 2.95f, 0.08f), steel);
        Cube(rack, "Right rail", new Vector3(0.68f, 1.65f, -0.80f), new Vector3(0.06f, 2.95f, 0.08f), steel);
        for (var i = 0; i < 7; i++)
        {
            var y = 0.38f + i * 0.40f;
            Cube(rack, "Hot swap server tray", new Vector3(0, y, -0.84f), new Vector3(1.22f, 0.28f, 0.10f), steel);
            Cube(rack, "Status LED", new Vector3(0.48f, y, -0.902f), new Vector3(0.10f, 0.055f, 0.025f), i % 3 == 0 ? team : cyan);
            Cube(rack, "Drive detail", new Vector3(-0.28f, y, -0.905f), new Vector3(0.23f, 0.045f, 0.022f), dark);
        }
        Cube(rack, "Rack crown", new Vector3(0, 3.32f, 0), new Vector3(1.83f, 0.09f, 1.52f), steel);
    }

    private static void CreateShippingCrate(Transform parent, Vector3 position, Material dark, Material steel, Material accent)
    {
        var crate = new GameObject("Industrial supply pod").transform;
        crate.SetParent(parent, false);
        crate.position = position;
        Cube(crate, "Pod body", new Vector3(0, 0.68f, 0), new Vector3(2.25f, 1.35f, 1.6f), dark);
        Cube(crate, "Pod lid", new Vector3(0, 1.37f, 0), new Vector3(2.32f, 0.13f, 1.66f), steel);
        for (var i = -2; i <= 2; i++)
            Cube(crate, "Reinforced pod rib", new Vector3(i * 0.41f, 0.69f, -0.82f), new Vector3(0.10f, 1.15f, 0.08f), steel);
        Cube(crate, "Pod hazard mark", new Vector3(0, 0.42f, -0.87f), new Vector3(1.42f, 0.11f, 0.045f), accent);
    }

    private static void CreateModels(Transform parent, Scene scene)
    {
        var group = new GameObject("02 | Member 4 model lineup").transform;
        group.SetParent(parent, false);
        var loaded = 0;
        var modelTransforms = new Dictionary<string, Transform>();
        foreach (var entry in Models)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(entry.path);
            if (source == null)
            {
                Debug.LogWarning("Member 4 game experience could not load model: " + entry.path);
                continue;
            }

            var model = PrefabUtility.InstantiatePrefab(source, scene) as GameObject;
            if (model == null) model = Object.Instantiate(source);
            model.name = entry.name + " | Imported GLB";
            model.transform.SetParent(group, false);
            model.transform.position = entry.position;
            model.transform.rotation = Quaternion.Euler(0, entry.yaw, 0);
            FitModel(model, entry.size);
            var bounds = GetBounds(model);
            if (!entry.elevated) model.transform.position += Vector3.up * Mathf.Max(0.2f, 0.28f - bounds.min.y);
            if (entry.name == "IP CAMERA")
            {
                if (PrefabUtility.IsPartOfPrefabInstance(model))
                    PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                AddCameraOptics(model);
            }
            CreateModelDock(group, entry.position, entry.team, Mathf.Clamp(entry.size * 0.63f, 1.45f, 4.6f), entry.elevated);
            AttachImportedAnimation(model, entry.path);
            AddIdleMotion(model, entry.name);
            modelTransforms[entry.name] = model.transform;
            loaded++;
        }

        AttachPreviewEffects(modelTransforms);
        Debug.Log("Loaded " + loaded + " of " + Models.Length + " Member 4 models into the game arena.");
    }

    private static void AddIdleMotion(GameObject model, string modelKey)
    {
        var motion = model.AddComponent<Member4VisualMotion>();
        switch (modelKey)
        {
            case "IP CAMERA":
                motion.yawSweepDegrees = 24f;
                motion.yawSweepFrequency = 0.52f;
                break;
            case "SMART PLUG":
                motion.pulseScale = 0.012f;
                motion.pulseFrequency = 1.3f;
                break;
            case "SMART SPEAKER":
                motion.pulseScale = 0.035f;
                motion.pulseFrequency = 0.72f;
                break;
            case "SCOUT DRONE":
                motion.hoverAmplitude = 0.22f;
                motion.hoverFrequency = 1.35f;
                motion.yawSpeed = 18f;
                motion.spinChildNameContains = "carbon propeller";
                motion.spinDegreesPerSecond = 1050f;
                break;
            case "DRONE SWARM":
                motion.hoverAmplitude = 0.12f;
                motion.hoverFrequency = 1.65f;
                motion.yawSpeed = -9f;
                motion.spinChildNameContains = "prop blade";
                motion.spinDegreesPerSecond = 900f;
                break;
            case "SAPPER BOT":
                motion.patrolDistance = 0.36f;
                motion.patrolFrequency = 0.58f;
                motion.yawSweepDegrees = 6f;
                motion.yawSweepFrequency = 0.58f;
                break;
            case "SHIELD DOME":
                motion.pulseScale = 0.026f;
                motion.pulseFrequency = 0.85f;
                break;
            case "GHOST REVEAL":
                motion.hoverAmplitude = 0.08f;
                motion.hoverFrequency = 0.78f;
                motion.yawSpeed = 8f;
                motion.pulseScale = 0.055f;
                motion.pulseFrequency = 0.65f;
                break;
            case "HIDDEN PLANT":
                motion.rollSweepDegrees = 3.5f;
                motion.rollSweepFrequency = 0.62f;
                break;
            case "HIDDEN BOOK":
                motion.hoverAmplitude = 0.045f;
                motion.hoverFrequency = 0.9f;
                break;
            case "CAPTURED FLAG":
                motion.yawSweepDegrees = 2.5f;
                motion.yawSweepFrequency = 0.46f;
                break;
        }
    }

    private static void AddCameraOptics(GameObject model)
    {
        var optics = new GameObject("Oversized sapphire camera lens | gameplay read");
        optics.transform.SetParent(model.transform, false);
        optics.transform.localPosition = new Vector3(0f, 0.91f, 0.69f);

        var barrel = Mat("IP camera | anodized lens bezel", "859DB3", 0.78f, 0.88f);
        var gasket = Mat("IP camera | lens gasket", "0B1119", 0.42f, 0.95f);
        var iris = Mat("IP camera | cyan iris ring", "138DCE", 0.55f, 0.92f, "24CFFF", 0.8f);
        var glass = Mat("IP camera | sapphire glass", "071C31", 0.48f, 0.98f, "168BFF", 0.3f);
        var pupil = Mat("IP camera | optical pupil", "02070D", 0.18f, 0.98f);
        var reflection = Mat("IP camera | lens reflection", "75E9FF", 0.12f, 0.95f, "45DFFF", 1.2f);
        var ir = Mat("IP camera | IR diode", "FF4D68", 0.2f, 0.75f, "FF2147", 1.1f);

        LensDisc(optics.transform, "Silver outer bezel", Vector3.zero, 0.245f, 0.10f, barrel);
        LensDisc(optics.transform, "Recessed black hood", new Vector3(0f, 0f, 0.051f), 0.202f, 0.045f, gasket);
        LensDisc(optics.transform, "Cyan iris ring", new Vector3(0f, 0f, 0.079f), 0.164f, 0.028f, iris);
        LensDisc(optics.transform, "Sapphire lens", new Vector3(0f, 0f, 0.099f), 0.132f, 0.026f, glass);
        LensDisc(optics.transform, "Dark optical pupil", new Vector3(0f, 0f, 0.117f), 0.074f, 0.018f, pupil);

        var glint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glint.name = "Lens glass highlight";
        glint.transform.SetParent(optics.transform, false);
        glint.transform.localPosition = new Vector3(-0.044f, 0.048f, 0.134f);
        glint.transform.localScale = new Vector3(0.035f, 0.035f, 0.012f);
        ApplyMat(glint, reflection);
        StripCollider(glint);

        for (var i = 0; i < 6; i++)
        {
            var angle = i * Mathf.PI / 3f;
            var diode = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            diode.name = "Infrared emitter " + (i + 1);
            diode.transform.SetParent(optics.transform, false);
            diode.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.205f, Mathf.Sin(angle) * 0.205f, 0.105f);
            diode.transform.localScale = Vector3.one * 0.026f;
            ApplyMat(diode, ir);
            StripCollider(diode);
        }
    }

    private static void LensDisc(Transform parent, string name, Vector3 position, float radius, float depth, Material material)
    {
        var disc = Cylinder(parent, name, position, new Vector3(radius * 2f, depth, radius * 2f), material);
        disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    private static void AttachPreviewEffects(Dictionary<string, Transform> models)
    {
        AddPreviewEffect(models, "DRONE SWARM", "Swarm_Pulse", new Vector3(0f, 0.1f, 0f), 1.0f);
        AddPreviewEffect(models, "SHIELD DOME", "Shield_Pulse", new Vector3(0f, 0.4f, 0f), 0.8f);
        AddPreviewEffect(models, "GHOST REVEAL", "Ghost_Reveal", new Vector3(0f, 0.2f, 0f), 0.8f);
        AddPreviewEffect(models, "FIREWALL", "Firewall_Activation", new Vector3(0f, 0.7f, -0.15f), 0.75f);
        AddPreviewEffect(models, "SAPPER BOT", "Smoke_Burst", new Vector3(0f, 0.2f, 0.25f), 0.65f);
        AddPreviewEffect(models, "SAPPER BOT", "Sparks_Burst", new Vector3(0f, 0.45f, -0.25f), 0.55f);
        AddPreviewEffect(models, "CAPTURED FLAG", "Captured_Flag_Burst", new Vector3(0f, 0.1f, 0f), 0.7f);
    }

    private static void AddPreviewEffect(Dictionary<string, Transform> models, string ownerKey, string effectName, Vector3 localPosition, float effectScale)
    {
        if (!models.TryGetValue(ownerKey, out var owner)) return;
        var prefabPath = "Assets/Prefabs/Member4_VFX/" + effectName + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            Debug.LogWarning("Member 4 preview effect is missing: " + prefabPath);
            return;
        }

        var effect = PrefabUtility.InstantiatePrefab(prefab, owner.gameObject.scene) as GameObject;
        if (effect == null) effect = Object.Instantiate(prefab);
        effect.name = effectName + " | Preview on " + ownerKey;
        effect.transform.SetParent(owner, false);
        effect.transform.localPosition = localPosition;
        effect.transform.localRotation = Quaternion.identity;
        var ownerScale = Mathf.Max(0.01f, owner.lossyScale.x);
        effect.transform.localScale = Vector3.one * (effectScale / ownerScale);
    }

    private static void CreateModelDock(Transform parent, Vector3 center, Color accent, float diameter, bool elevated)
    {
        if (elevated) return;
        var group = new GameObject("Holographic display dock").transform;
        group.SetParent(parent, false);
        group.position = new Vector3(center.x, 0, center.z);
        var teamMaterial = accent.r > 0.8f ? Mat("Dock | red", "F0445C", 0.28f, 0.42f, "F0445C", 0.65f) :
            accent.g > 0.82f ? Mat("Dock | cyan", "36DFFF", 0.22f, 0.4f, "36DFFF", 0.6f) :
            Mat("Dock | blue", "168BFF", 0.3f, 0.43f, "168BFF", 0.58f);
        var body = Mat("Dock | graphite", "111D2A", 0.62f, 0.68f);
        Cylinder(group, "Dock shadow base", new Vector3(0, 0.02f, 0), new Vector3(diameter * 1.1f, 0.12f, diameter * 1.1f), body);
        Cylinder(group, "Dock light rim", new Vector3(0, 0.09f, 0), new Vector3(diameter * 1.03f, 0.035f, diameter * 1.03f), teamMaterial);
        Cylinder(group, "Dock top", new Vector3(0, 0.145f, 0), new Vector3(diameter * 0.91f, 0.08f, diameter * 0.91f), body);
        for (var i = 0; i < 24; i++)
        {
            var angle = i * Mathf.PI / 12f;
            var radius = diameter * 0.51f;
            var tick = Cube(group, "Radial dock light", new Vector3(Mathf.Sin(angle) * radius, 0.105f, Mathf.Cos(angle) * radius),
                new Vector3(0.055f, 0.035f, diameter * 0.12f), teamMaterial);
            tick.transform.rotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0);
        }
    }

    private static void AttachImportedAnimation(GameObject model, string path)
    {
        var clips = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
            .Where(clip => clip != null && clip.length > 0.01f && !clip.name.StartsWith("__preview__"))
            .ToArray();
        if (clips.Length == 0) return;

        var animator = model.GetComponentInChildren<Animator>(true);
        if (animator == null) return;
        var controllerPath = AnimationFolder + "/" + model.name.Replace(" | Imported GLB", string.Empty).Replace(' ', '_') + "_Game.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            var state = controller.layers[0].stateMachine.AddState("Idle | " + clips[0].name);
            state.motion = clips[0];
            controller.layers[0].stateMachine.defaultState = state;
        }
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        EditorUtility.SetDirty(animator);
    }

    private static void FitModel(GameObject model, float targetSize)
    {
        var bounds = GetBounds(model);
        var currentSize = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
        if (currentSize > 0.001f) model.transform.localScale *= targetSize / currentSize;
    }

    private static Bounds GetBounds(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(model.transform.position, Vector3.one);
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    private static void CreateWorldLighting(Transform parent)
    {
        var keyObject = new GameObject("03 | Cool overhead key light");
        keyObject.transform.SetParent(parent, false);
        keyObject.transform.rotation = Quaternion.Euler(48, -28, 0);
        var key = keyObject.AddComponent<Light>();
        key.type = LightType.Directional;
        key.color = Hex("D6E7FF");
        key.intensity = 1.55f;
        key.shadows = LightShadows.Soft;
        key.shadowStrength = 0.72f;
        key.shadowBias = 0.045f;

        PointLight(parent, "Blue defender bounce", new Vector3(-9, 5.0f, 4.5f), Hex("168BFF"), 24f, 18f);
        PointLight(parent, "Red attacker bounce", new Vector3(9, 5.0f, 5.5f), Hex("FF405C"), 22f, 16f);
        PointLight(parent, "Cyan portal fill", new Vector3(0, 7.0f, 12.0f), Hex("36DFFF"), 25f, 22f);
        PointLight(parent, "Warm deck bounce", new Vector3(0, 3.1f, -5.0f), Hex("FFBF75"), 15f, 8f);
    }

    private static void PointLight(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
    {
        var lightObject = new GameObject(name);
        lightObject.transform.SetParent(parent, false);
        lightObject.transform.position = position;
        var light = lightObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        light.shadows = LightShadows.None;
        light.renderMode = LightRenderMode.ForcePixel;
    }

    private static void CreateCamera(Transform parent)
    {
        var cameraObject = new GameObject("04 | Game camera");
        cameraObject.transform.SetParent(parent, false);
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0, 15.2f, -25.5f);
        cameraObject.transform.LookAt(new Vector3(0, 1.3f, 3.4f));
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 43f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 110f;
        camera.allowHDR = true;
        camera.allowMSAA = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Hex("07111D");
        camera.depth = -1;
        var audio = cameraObject.AddComponent<AudioListener>();
        audio.enabled = true;
    }

    private static void CreateGameHud()
    {
        var canvasObject = new GameObject("05 | In-game HUD | visual concept");
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.45f;
        canvasObject.AddComponent<GraphicRaycaster>();
        var root = canvasObject.GetComponent<RectTransform>();

        var palette = new HudPalette
        {
            background = Hex("0A1422", 0.965f),
            panel = Hex("111E2D", 0.94f),
            panelLight = Hex("192A3A", 0.98f),
            border = Hex("304559", 0.82f),
            white = Hex("F2F6FB"),
            secondary = Hex("9FB2C5"),
            muted = Hex("647D93"),
            blue = Hex("43A7FF"),
            cyan = Hex("39E2F2"),
            red = Hex("FF6376"),
            amber = Hex("F5BF67"),
            green = Hex("59D39A")
        };

        CreateHeader(root, palette);
        CreateMissionPanel(root, palette);
        CreateTargetPanel(root, palette);
        CreateBottomHud(root, palette);
    }

    private struct HudPalette
    {
        public Color background, panel, panelLight, border, white, secondary, muted, blue, cyan, red, amber, green;
    }

    private static void CreateHeader(RectTransform root, HudPalette p)
    {
        var header = Panel("Top command bar", root, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -92), Vector2.zero, p.background);
        Line("Header lower edge", header, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, -1), Vector2.zero, p.border, 2);
        Line("Header status cyan", header, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(5, 0), p.cyan, 5);

        Text("Brand slash", header, "//", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(25, -20), new Vector2(74, 20), 30, p.cyan, TextAlignmentOptions.Center, true);
        Text("Brand", header, "IOT SIEGE", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(76, -20), new Vector2(275, 20), 25, p.white, TextAlignmentOptions.Left, true);
        Text("Mode", header, "NETWORK DEFENSE  /  LIVE MATCH", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(278, -20), new Vector2(565, 20), 13, p.secondary, TextAlignmentOptions.Left, false);

        Text("Match timer", header, "04 : 32", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-75, -22), new Vector2(75, 22), 26, p.white, TextAlignmentOptions.Center, true);
        Text("Match label", header, "MATCH 04  /  PORT HOUSE", new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-170, 3), new Vector2(170, 27), 11, p.muted, TextAlignmentOptions.Center, true);

        Text("Defender team", header, "DEFENDER", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-595, -17), new Vector2(-478, 17), 14, p.blue, TextAlignmentOptions.Right, true);
        Text("Team state", header, "HQ SECURE", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-470, -17), new Vector2(-365, 17), 12, p.green, TextAlignmentOptions.Right, true);
        Line("Team divider", header, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-348, -21), new Vector2(-347, 21), p.border, 1);
        Text("Credits", header, "CREDITS   450", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-328, -17), new Vector2(-157, 17), 13, p.amber, TextAlignmentOptions.Center, true);
        Text("Latency", header, "PING  24 MS", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-150, -17), new Vector2(-22, 17), 12, p.secondary, TextAlignmentOptions.Right, false);
    }

    private static void CreateMissionPanel(RectTransform root, HudPalette p)
    {
        var card = Panel("Mission and objective panel", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(32, -464), new Vector2(352, -126), p.panel);
        Border(card, p.border);
        Text("Eyebrow", card, "OPERATION  /  04", new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -52), new Vector2(-18, -17), 12, p.cyan, TextAlignmentOptions.Left, true);
        Text("Mission title", card, "Secure the\nPort House", new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -133), new Vector2(-18, -54), 25, p.white, TextAlignmentOptions.Left, true);
        Line("Mission divider", card, new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -145), new Vector2(-20, -144), p.border, 1);
        Text("Objective label", card, "PRIMARY OBJECTIVE", new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -181), new Vector2(-18, -156), 11, p.muted, TextAlignmentOptions.Left, true);
        Text("Objective", card, "Keep the smart-home\nnetwork online", new Vector2(0, 1), new Vector2(1, 1), new Vector2(20, -232), new Vector2(-18, -187), 16, p.secondary, TextAlignmentOptions.Left, false);

        var status = Panel("Network status strip", card, new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 16), new Vector2(-16, 79), p.panelLight);
        Text("Node count", status, "3 / 4", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, -18), new Vector2(75, 18), 22, p.white, TextAlignmentOptions.Left, true);
        Text("Node label", status, "DEVICES ONLINE", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(83, -15), new Vector2(220, 15), 11, p.secondary, TextAlignmentOptions.Left, true);
        Text("Network risk", status, "ELEVATED", new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-101, -15), new Vector2(-12, 15), 11, p.amber, TextAlignmentOptions.Right, true);
        Line("Network health base", status, new Vector2(0, 0), new Vector2(1, 0), new Vector2(12, 9), new Vector2(-12, 13), p.border, 4);
        Line("Network health fill", status, new Vector2(0, 0), new Vector2(0.72f, 0), new Vector2(12, 9), new Vector2(-12, 13), p.amber, 4);

        Text("Phase", card, "PHASE 01  /  BUILD", new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, -1), new Vector2(-20, 13), 10, p.muted, TextAlignmentOptions.Left, true);
    }

    private static void CreateTargetPanel(RectTransform root, HudPalette p)
    {
        var card = Panel("Target telemetry panel", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-352, -415), new Vector2(-32, -126), p.panel);
        Border(card, p.border);
        Text("Scan label", card, "LIVE SCAN", new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -45), new Vector2(-18, -14), 11, p.cyan, TextAlignmentOptions.Left, true);
        Text("Target name", card, "PORT HOUSE / GW-04", new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -79), new Vector2(-18, -45), 17, p.white, TextAlignmentOptions.Left, true);
        Text("Target details", card, "192.168.1.1     TCP 22 / 80", new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -109), new Vector2(-18, -80), 11, p.secondary, TextAlignmentOptions.Left, false);

        var risk = Panel("Risk badge", card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, -152), new Vector2(130, -121), Hex("4B331A", 0.9f));
        Text("Risk text", risk, "RISK  /  HIGH", new Vector2(0, 0), new Vector2(1, 1), new Vector2(6, 0), new Vector2(-6, 0), 11, p.amber, TextAlignmentOptions.Center, true);
        Text("CVE label", card, "EXPOSED SERVICES", new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -188), new Vector2(-18, -160), 10, p.muted, TextAlignmentOptions.Left, true);
        Text("Service 1", card, "SSH          OPEN", new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -219), new Vector2(-18, -190), 13, p.red, TextAlignmentOptions.Left, false);
        Text("Service 2", card, "HTTP         REVIEW", new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -248), new Vector2(-18, -220), 13, p.amber, TextAlignmentOptions.Left, false);
        Line("Telemetry divider", card, new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -261), new Vector2(-18, -260), p.border, 1);
        Text("Scanner state", card, "RECON COMPLETE", new Vector2(0, 0), new Vector2(1, 0), new Vector2(18, 19), new Vector2(-18, 44), 11, p.green, TextAlignmentOptions.Left, true);
        Text("Scanner detail", card, "Last sweep  00:18 ago", new Vector2(0, 0), new Vector2(1, 0), new Vector2(18, 1), new Vector2(-18, 25), 11, p.secondary, TextAlignmentOptions.Left, false);
    }

    private static void CreateBottomHud(RectTransform root, HudPalette p)
    {
        var bar = Panel("Bottom loadout band", root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 196), Hex("08121F", 0.98f));
        Line("Bottom upper edge", bar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 2), p.border, 2);

        Text("Loadout heading", bar, "DEPLOYABLE DEVICES", new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -42), new Vector2(280, -14), 12, p.secondary, TextAlignmentOptions.Left, true);
        Text("Loadout helper", bar, "SELECT A DEVICE  /  PLACE IN THE SHARED ROOM", new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -67), new Vector2(360, -43), 10, p.muted, TextAlignmentOptions.Left, false);

        CreateDeviceCard(bar, p, 0, "RT", "ROUTER", "DEFENDER  /  NETWORK", "120", p.blue, true);
        CreateDeviceCard(bar, p, 1, "IP", "IP CAMERA", "DEFENDER  /  SENSOR", "90", p.cyan, false);
        CreateDeviceCard(bar, p, 2, "SP", "SMART PLUG", "DEFENDER  /  DEVICE", "60", p.blue, false);
        CreateDeviceCard(bar, p, 3, "AU", "SMART SPEAKER", "DEFENDER  /  DEVICE", "80", p.blue, false);

        var map = Panel("Mini map panel", bar, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-345, -73), new Vector2(-32, 71), p.panel);
        Border(map, p.border);
        Text("Map heading", map, "ROOM OVERVIEW", new Vector2(0, 1), new Vector2(1, 1), new Vector2(12, -30), new Vector2(-12, -9), 10, p.muted, TextAlignmentOptions.Left, true);
        var mapArea = Panel("Mini map field", map, new Vector2(0, 0), new Vector2(1, 1), new Vector2(12, 12), new Vector2(-12, -36), Hex("0A1522", 1f));
        for (var i = 1; i <= 3; i++)
        {
            Line("Map grid horizontal", mapArea, new Vector2(0, i / 4f), new Vector2(1, i / 4f), new Vector2(0, -0.5f), new Vector2(0, 0.5f), p.border, 1);
            Line("Map grid vertical", mapArea, new Vector2(i / 4f, 0), new Vector2(i / 4f, 1), new Vector2(-0.5f, 0), new Vector2(0.5f, 0), p.border, 1);
        }
        MapMarker(mapArea, new Vector2(0.50f, 0.62f), p.blue, 12);
        MapMarker(mapArea, new Vector2(0.31f, 0.36f), p.cyan, 8);
        MapMarker(mapArea, new Vector2(0.67f, 0.35f), p.red, 9);
        MapMarker(mapArea, new Vector2(0.56f, 0.40f), p.amber, 7);
    }

    private static void CreateDeviceCard(RectTransform parent, HudPalette p, int index, string code, string title, string sub, string cost, Color accent, bool selected)
    {
        const float cardWidth = 252f;
        const float gap = 12f;
        var x = 386f + index * (cardWidth + gap);
        var card = Panel("Device card | " + title, parent, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, -75), new Vector2(x + cardWidth, 75), selected ? Hex("182B3E", 1f) : p.panel);
        Border(card, selected ? accent : p.border);
        Line("Card left accent", card, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0), new Vector2(4, 0), accent, 4);

        var icon = Panel("Card icon tile", card, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(13, -25), new Vector2(63, 25), Hex(selected ? "1C4361" : "192838", 1f));
        Text("Device initials", icon, code, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, 0), 14, accent, TextAlignmentOptions.Center, true);
        Text("Device title", card, title, new Vector2(0, 1), new Vector2(1, 1), new Vector2(74, -38), new Vector2(-12, -13), 14, p.white, TextAlignmentOptions.Left, true);
        Text("Device role", card, sub, new Vector2(0, 1), new Vector2(1, 1), new Vector2(74, -62), new Vector2(-12, -39), 9, p.secondary, TextAlignmentOptions.Left, false);
        Line("Card footer rule", card, new Vector2(0, 0), new Vector2(1, 0), new Vector2(12, 34), new Vector2(-12, 35), p.border, 1);
        Text("Device price", card, cost + " CR", new Vector2(0, 0), new Vector2(0, 0), new Vector2(13, 7), new Vector2(94, 31), 13, p.amber, TextAlignmentOptions.Left, true);
        var action = Panel("Device state", card, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-98, 7), new Vector2(-12, 32), selected ? accent : Hex("263647", 1f));
        Text("Device action", action, selected ? "SELECTED" : "READY", new Vector2(0, 0), new Vector2(1, 1), new Vector2(2, 1), new Vector2(-2, -1), 9, selected ? Hex("06121E") : p.secondary, TextAlignmentOptions.Center, true);
    }

    private static void MapMarker(RectTransform parent, Vector2 position, Color color, float size)
    {
        var marker = Panel("Map device marker", parent, position, position, new Vector2(-size * 0.5f, -size * 0.5f), new Vector2(size * 0.5f, size * 0.5f), color);
        marker.GetComponent<Image>().sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd") ?? uiSprite;
    }

    private static RectTransform Panel(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        var image = gameObject.GetComponent<Image>();
        image.sprite = uiSprite;
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static void Border(RectTransform parent, Color color)
    {
        Line("Panel border top", parent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -1), Vector2.zero, color, 1);
        Line("Panel border bottom", parent, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 1), color, 1);
        Line("Panel border left", parent, new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(1, 0), color, 1);
        Line("Panel border right", parent, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-1, 0), Vector2.zero, color, 1);
    }

    private static void Line(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color, float thickness)
    {
        Panel(name, parent, anchorMin, anchorMax, offsetMin, offsetMax, color);
    }

    private static TextMeshProUGUI Text(string name, RectTransform parent, string value, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 offsetMin, Vector2 offsetMax, float size, Color color, TextAlignmentOptions alignment, bool bold)
    {
        var gameObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        var rect = gameObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        var label = gameObject.GetComponent<TextMeshProUGUI>();
        label.text = value;
        label.font = uiFont;
        label.fontSize = size;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.color = color;
        label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Truncate;
        label.raycastTarget = false;
        return label;
    }

    private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        ApplyMat(item, material);
        StripCollider(item);
        return item;
    }

    private static GameObject Cylinder(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var item = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        item.name = name;
        item.transform.SetParent(parent, false);
        item.transform.localPosition = position;
        item.transform.localScale = scale;
        ApplyMat(item, material);
        StripCollider(item);
        return item;
    }

    private static void StripCollider(GameObject item)
    {
        var collider = item.GetComponent<Collider>();
        if (collider != null) Object.DestroyImmediate(collider);
    }

    private static void ApplyMat(GameObject target, Material material)
    {
        var renderer = target.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
    }

    private static Material Mat(string name, string baseHex, float metallic, float smoothness, string emissionHex = null, float emissionStrength = 0)
    {
        var safeName = string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_'));
        var path = MaterialFolder + "/" + safeName + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard") ?? Shader.Find("Unlit/Color");
        if (material == null) material = new Material(shader) { name = safeName };
        material.shader = shader;
        var baseColor = Hex(baseHex);
        material.color = baseColor;
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", baseColor);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
        if (!string.IsNullOrEmpty(emissionHex) && material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", Hex(emissionHex) * emissionStrength);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) AssetDatabase.CreateAsset(material, path);
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Color Hex(string value, float alpha = 1f)
    {
        if (!value.StartsWith("#")) value = "#" + value;
        ColorUtility.TryParseHtmlString(value, out var color);
        color.a = alpha;
        return color;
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
