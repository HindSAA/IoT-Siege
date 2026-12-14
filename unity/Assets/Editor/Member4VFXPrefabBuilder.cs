using UnityEditor;
using UnityEngine;

/// <summary>Creates reusable Member 4 particle-effect prefabs for Unity gameplay integration.</summary>
public static class Member4VFXPrefabBuilder
{
    private const string Folder = "Assets/Prefabs/Member4_VFX";
    private const string MaterialFolder = "Assets/Materials/Member4_VFX";
    private const string MaterialPath = MaterialFolder + "/Member4_VFX_Unlit.mat";
    private static Material SharedMaterial;

    private struct Spec
    {
        public string name;
        public Color color;
        public Color endColor;
        public ParticleSystemShapeType shape;
        public Vector3 shapeScale;
        public float radius;
        public float coneAngle;
        public int burstCount;
        public float rate;
        public Vector2 lifetime;
        public Vector2 speed;
        public Vector2 size;
        public float gravity;
        public bool loop;
        public bool noise;
        public bool shrink;
    }

    [MenuItem("IoT Siege/Build Member 4 VFX Prefabs")]
    public static void BuildAll()
    {
        EnsureFolder("Assets/Prefabs");
        EnsureFolder(Folder);
        EnsureFolder("Assets/Materials");
        EnsureFolder(MaterialFolder);
        SharedMaterial = LoadOrCreateVFXMaterial();

        Save(new Spec { name="Smoke_Burst", color=new Color(0.38f,0.58f,0.70f,0.55f), endColor=new Color(0.10f,0.22f,0.32f,0f), shape=ParticleSystemShapeType.Cone, shapeScale=new Vector3(0.45f,0.12f,0.45f), radius=0.20f, coneAngle=22f, burstCount=24, lifetime=new Vector2(1.1f,1.8f), speed=new Vector2(0.18f,0.55f), size=new Vector2(0.18f,0.38f), gravity=-0.04f, noise=true, shrink=false });
        Save(new Spec { name="Sparks_Burst", color=new Color(1.0f,0.63f,0.20f,1f), endColor=new Color(1.0f,0.92f,0.52f,0f), shape=ParticleSystemShapeType.Cone, shapeScale=new Vector3(0.10f,0.10f,0.10f), radius=0.04f, coneAngle=68f, burstCount=42, lifetime=new Vector2(0.32f,0.78f), speed=new Vector2(1.6f,3.4f), size=new Vector2(0.035f,0.075f), gravity=0.24f, shrink=true });
        Save(new Spec { name="Swarm_Pulse", color=new Color(0.30f,0.72f,1.0f,0.95f), endColor=new Color(1.0f,0.30f,0.42f,0.1f), shape=ParticleSystemShapeType.Sphere, shapeScale=Vector3.one, radius=0.72f, rate=20f, lifetime=new Vector2(1.1f,1.8f), speed=new Vector2(0.08f,0.32f), size=new Vector2(0.035f,0.08f), noise=true, loop=true, shrink=true });
        Save(new Spec { name="Shield_Pulse", color=new Color(0.30f,0.78f,1.0f,0.9f), endColor=new Color(0.45f,0.95f,1.0f,0f), shape=ParticleSystemShapeType.Hemisphere, shapeScale=new Vector3(1.25f,0.65f,1.25f), radius=0.85f, burstCount=54, lifetime=new Vector2(0.55f,1.05f), speed=new Vector2(0.45f,1.3f), size=new Vector2(0.025f,0.065f), noise=true, shrink=true });
        Save(new Spec { name="Ghost_Reveal", color=new Color(0.38f,0.91f,1.0f,0.9f), endColor=new Color(0.16f,0.62f,1.0f,0f), shape=ParticleSystemShapeType.Sphere, shapeScale=Vector3.one, radius=0.48f, burstCount=36, lifetime=new Vector2(0.75f,1.35f), speed=new Vector2(0.25f,0.9f), size=new Vector2(0.035f,0.09f), noise=true, shrink=true });
        Save(new Spec { name="Firewall_Activation", color=new Color(0.22f,0.69f,1.0f,0.95f), endColor=new Color(0.32f,0.91f,1.0f,0f), shape=ParticleSystemShapeType.Box, shapeScale=new Vector3(2.4f,1.8f,0.10f), radius=0f, burstCount=48, lifetime=new Vector2(0.45f,1.05f), speed=new Vector2(0.28f,1.1f), size=new Vector2(0.03f,0.08f), noise=true, shrink=true });
        Save(new Spec { name="Captured_Flag_Burst", color=new Color(1.0f,0.72f,0.22f,1f), endColor=new Color(1.0f,0.40f,0.22f,0f), shape=ParticleSystemShapeType.Cone, shapeScale=new Vector3(0.42f,0.12f,0.42f), radius=0.18f, coneAngle=38f, burstCount=32, lifetime=new Vector2(0.75f,1.45f), speed=new Vector2(0.75f,1.9f), size=new Vector2(0.04f,0.10f), gravity=0.18f, shrink=true });

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Built 7 reusable Member 4 particle-effect prefabs at " + Folder);
    }

    private static void Save(Spec spec)
    {
        var root = new GameObject(spec.name);
        var system = root.AddComponent<ParticleSystem>();
        var main = system.main;
        main.duration = spec.loop ? 3f : 1f;
        main.loop = spec.loop;
        main.playOnAwake = true;
        main.stopAction = spec.loop ? ParticleSystemStopAction.None : ParticleSystemStopAction.Destroy;
        main.startLifetime = new ParticleSystem.MinMaxCurve(spec.lifetime.x, spec.lifetime.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(spec.speed.x, spec.speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(spec.size.x, spec.size.y);
        main.startColor = spec.color;
        main.gravityModifier = spec.gravity;
        main.maxParticles = 320;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var emission = system.emission;
        emission.enabled = true;
        emission.rateOverTime = spec.rate;
        if (spec.burstCount > 0)
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)spec.burstCount) });

        var shape = system.shape;
        shape.enabled = true;
        shape.shapeType = spec.shape;
        shape.scale = spec.shapeScale;
        shape.radius = spec.radius;
        if (spec.coneAngle > 0f) shape.angle = spec.coneAngle;

        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(spec.color,0f), new GradientColorKey(spec.endColor,1f) },
            new[] { new GradientAlphaKey(spec.color.a,0f), new GradientAlphaKey(spec.color.a,0.12f), new GradientAlphaKey(0f,1f) });
        var colorLife = system.colorOverLifetime;
        colorLife.enabled = true;
        colorLife.color = new ParticleSystem.MinMaxGradient(gradient);

        var sizeLife = system.sizeOverLifetime;
        sizeLife.enabled = true;
        sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, spec.shrink ? 1f : 0.5f, 1f, spec.shrink ? 0f : 1.6f));

        if (spec.noise)
        {
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.22f;
            noise.frequency = 0.48f;
            noise.scrollSpeed = 0.25f;
        }

        var renderer = root.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.sortingFudge = 1f;
        renderer.sharedMaterial = SharedMaterial;
        PrefabUtility.SaveAsPrefabAsset(root, Folder + "/" + spec.name + ".prefab");
        Object.DestroyImmediate(root);
    }

    private static Material LoadOrCreateVFXMaterial()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (material != null) return material;

        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null)
        {
            Debug.LogWarning("Member 4 VFX shader not found. Particle prefabs will use Unity's default renderer material.");
            return null;
        }

        material = new Material(shader) { name = "Member4_VFX_Unlit" };
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
        AssetDatabase.CreateAsset(material, MaterialPath);
        return material;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        var parent = System.IO.Path.GetDirectoryName(path).Replace('\\','/');
        var name = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent,name);
    }
}
