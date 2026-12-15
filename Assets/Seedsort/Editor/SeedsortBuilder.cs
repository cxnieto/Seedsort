using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

public static class SeedsortBuilder
{
    const string Root = "Assets/Seedsort", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Grove.unity";
    const float Surface = 1.6f;

    static Shader lit;
    static readonly Dictionary<string, Material> mats = new();

    [MenuItem("Seedsort/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root);
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        lit = Shader.Find("Universal Render Pipeline/Lit");
        mats.Clear();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var (soft, ring, leaf) = ParticleMaterials();
        Environment();
        var sprout = Backdrop(soft);

        var tree = new GameObject("Tree").AddComponent<TreeView>();
        var templates = new GameObject("Templates").transform;
        tree.template = NodeTemplate(templates, ring);
        tree.sprout = sprout;
        var seed = SeedObject();

        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.transform.position = new Vector3(0f, -2f, -20f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 60f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.55f, 0.78f, 0.95f);
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        var grove = new GameObject("Seedsort").AddComponent<Grove>();
        grove.view = tree;
        grove.seed = seed;
        grove.cam = cam;
        foreach (Transform t in templates) t.gameObject.SetActive(false);

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Seedsort";
        PlayerSettings.bundleVersion = "1.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Seedsort: grove built. Press Play.");
    }

    [MenuItem("Seedsort/Build Windows", priority = 20)]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine("Builds", "Windows", "Seedsort.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary s = report.summary;
        Debug.Log($"Seedsort build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB");
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path[..i], path[(i + 1)..]);
    }

    static void ImportArt()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources", Root + "/Art" }))
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not TextureImporter importer) continue;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    static Texture2D Tex(string name, int w, int h, Func<int, int, Color> f, TextureWrapMode wrap = TextureWrapMode.Repeat)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = wrap, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x, y);
        t.SetPixels(px);
        t.Apply(true);
        AssetDatabase.CreateAsset(t, $"{Gen}/{name}.asset");
        return t;
    }

    static Material Mat(string name, Color color, float smooth = 0.3f, Texture2D tex = null, Vector2? tiling = null, Color? emission = null)
    {
        if (mats.TryGetValue(name, out var existing)) return existing;
        var m = new Material(lit) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        if (tex)
        {
            m.SetTexture("_BaseMap", tex);
            if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m, $"{Gen}/M_{name}.mat");
        mats[name] = m;
        return m;
    }

    static Material Unlit(string name, Texture2D tex)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
        m.SetTexture("_BaseMap", tex);
        AssetDatabase.CreateAsset(m, $"{Gen}/M_{name}.mat");
        return m;
    }

    static Material ParticleMat(string name, string tex, Color tint)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
        m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/FX/{tex}.png"));
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 2f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.One);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        string path = $"{Root}/Resources/FX/{name}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static (Material, Material, Material) ParticleMaterials()
    {
        Folder(Root + "/Resources/FX");
        return (ParticleMat("M_Soft", "soft_dot", Color.white), ParticleMat("M_Ring", "ring", new Color(1f, 0.85f, 0.45f, 0.55f)), ParticleMat("M_Leaf", "leaf", Color.white));
    }

    static void Environment()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.85f);
        sun.intensity = 1.1f;
        sun.shadows = LightShadows.None;
        sun.transform.rotation = Quaternion.Euler(35f, 25f, 0f);
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.7f, 0.75f, 0.8f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.48f, 0.42f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.24f, 0.2f);

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Gen + "/SeedsortProfile.asset");
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.6f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true);
        color.saturation.Override(12f);
        color.contrast.Override(6f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.25f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        vol.sharedProfile = profile;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        if (euler.HasValue) go.transform.localRotation = Quaternion.Euler(euler.Value);
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ShadowCastingMode.Off;
        return go;
    }

    static Transform Backdrop(Material soft)
    {
        var rng = new System.Random(8);
        var soil = Tex("T_Soil", 256, 256, (x, y) =>
        {
            float band = Mathf.PerlinNoise(x * 0.01f, y * 0.06f);
            float grain = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.08f;
            var a = new Color(0.36f, 0.24f, 0.16f);
            var b = new Color(0.27f, 0.17f, 0.11f);
            var c = Color.Lerp(a, b, Mathf.SmoothStep(0.35f, 0.65f, band));
            float speck = Mathf.PerlinNoise(x * 0.6f + 31f, y * 0.6f) > 0.78f ? 0.08f : 0f;
            return new Color(c.r - grain + speck, c.g - grain + speck * 0.8f, c.b - grain + speck * 0.6f);
        });
        var sky = Tex("T_Sky", 4, 128, (x, y) => Color.Lerp(new Color(0.98f, 0.86f, 0.62f), new Color(0.48f, 0.72f, 0.95f), y / 127f), TextureWrapMode.Clamp);
        var world = new GameObject("Backdrop").transform;
        Part(PrimitiveType.Quad, "Soil", world, new Vector3(0f, Surface - 40f, 3f), new Vector3(140f, 80f, 1f), Mat("Soil", Color.white, 0.05f, soil, new Vector2(14f, 8f)));
        Part(PrimitiveType.Quad, "Sky", world, new Vector3(0f, Surface + 20f, 3.2f), new Vector3(140f, 40f, 1f), Unlit("Sky", sky));
        Part(PrimitiveType.Cube, "Grass", world, new Vector3(0f, Surface + 0.05f, 2.5f), new Vector3(140f, 0.5f, 1f), Mat("Grass", new Color(0.38f, 0.66f, 0.3f), 0.3f));
        Part(PrimitiveType.Cube, "Topsoil", world, new Vector3(0f, Surface - 0.35f, 2.6f), new Vector3(140f, 0.4f, 1f), Mat("Topsoil", new Color(0.44f, 0.3f, 0.2f), 0.1f));
        for (int i = 0; i < 70; i++)
        {
            float x = (float)(rng.NextDouble() * 60 - 30), y = Surface - 1f - (float)rng.NextDouble() * 22f;
            float s = 0.2f + (float)rng.NextDouble() * 0.5f;
            Part(PrimitiveType.Sphere, "Pebble", world, new Vector3(x, y, 2.6f), new Vector3(s * 1.4f, s, 0.3f), Mat(i % 3 == 0 ? "PebbleLight" : "Pebble", i % 3 == 0 ? new Color(0.62f, 0.55f, 0.5f) : new Color(0.45f, 0.38f, 0.34f), 0.4f));
        }
        for (int i = 0; i < 9; i++)
        {
            float x = (float)(rng.NextDouble() * 50 - 25);
            if (Mathf.Abs(x) < 3f) continue;
            var m = new GameObject("Glowcap").transform;
            m.SetParent(world, false);
            m.localPosition = new Vector3(x, Surface - 0.9f - (float)rng.NextDouble() * 14f, 2.4f);
            Part(PrimitiveType.Cylinder, "Stem", m, new Vector3(0f, 0.18f, 0f), new Vector3(0.1f, 0.18f, 0.1f), Mat("Stem", new Color(0.9f, 0.88f, 0.8f), 0.3f));
            Part(PrimitiveType.Sphere, "Cap", m, new Vector3(0f, 0.4f, 0f), new Vector3(0.45f, 0.22f, 0.45f), Mat("Cap", new Color(0.3f, 0.9f, 0.8f), 0.5f, null, null, new Color(0.25f, 1.4f, 1.2f)));
        }
        for (int i = 0; i < 14; i++)
        {
            float x = (float)(rng.NextDouble() * 60 - 30);
            Part(PrimitiveType.Sphere, "Tuft", world, new Vector3(x, Surface + 0.35f, 2.2f), new Vector3(0.6f, 0.5f, 0.4f), Mat("Grass", new Color(0.38f, 0.66f, 0.3f), 0.3f));
        }
        var sprout = new GameObject("Sprout").transform;
        sprout.SetParent(world, false);
        sprout.localPosition = new Vector3(0f, Surface, 0f);
        var leafMat = Mat("Leaf", new Color(0.4f, 0.78f, 0.32f), 0.4f, null, null, new Color(0.05f, 0.15f, 0.03f));
        Part(PrimitiveType.Cylinder, "Shoot", sprout, new Vector3(0f, 0.6f, 0f), new Vector3(0.14f, 0.6f, 0.14f), leafMat);
        Part(PrimitiveType.Sphere, "Leaf L", sprout, new Vector3(-0.45f, 1.2f, 0f), new Vector3(0.8f, 0.3f, 0.4f), leafMat, new Vector3(0f, 0f, 25f));
        Part(PrimitiveType.Sphere, "Leaf R", sprout, new Vector3(0.45f, 1.3f, 0f), new Vector3(0.8f, 0.3f, 0.4f), leafMat, new Vector3(0f, 0f, -30f));

        var spores = new GameObject("Spores").AddComponent<ParticleSystem>();
        spores.transform.position = new Vector3(0f, Surface - 10f, 1.5f);
        var main = spores.main;
        main.loop = true;
        main.startLifetime = 8f;
        main.startSpeed = 0.15f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.9f, 0.5f, 0.7f), new Color(0.5f, 1f, 0.9f, 0.6f));
        main.maxParticles = 200;
        var emission = spores.emission;
        emission.rateOverTime = 12f;
        var shape = spores.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(40f, 20f, 0.5f);
        spores.GetComponent<ParticleSystemRenderer>().sharedMaterial = soft;
        return sprout;
    }

    static NodeView NodeTemplate(Transform parent, Material ring)
    {
        var go = new GameObject("Node");
        go.transform.SetParent(parent, false);
        var view = go.AddComponent<NodeView>();
        var wood = Mat("Knot", new Color(0.92f, 0.8f, 0.6f), 0.35f, null, null, new Color(0.12f, 0.08f, 0.03f));
        Part(PrimitiveType.Cylinder, "Knot", go.transform, Vector3.zero, new Vector3(1.05f, 0.12f, 1.05f), wood, new Vector3(90f, 0f, 0f));
        Part(PrimitiveType.Cylinder, "Rim", go.transform, new Vector3(0f, 0f, 0.05f), new Vector3(1.2f, 0.1f, 1.2f), Mat("RootBark", new Color(0.42f, 0.26f, 0.14f), 0.3f, null, null, new Color(0.08f, 0.04f, 0.01f)), new Vector3(90f, 0f, 0f));
        var glow = Part(PrimitiveType.Quad, "Glow", go.transform, new Vector3(0f, 0f, 0.2f), Vector3.one * 1.25f, ring);
        view.glow = glow.transform;
        var branch = Part(PrimitiveType.Cylinder, "Branch", go.transform, new Vector3(0f, 0.8f, 0.3f), Vector3.one * 0.2f, Mat("RootBark", new Color(0.42f, 0.26f, 0.14f), 0.3f, null, null, new Color(0.08f, 0.04f, 0.01f)));
        view.branch = branch.transform;
        return view;
    }

    static Seed SeedObject()
    {
        var go = new GameObject("Seed");
        var seed = go.AddComponent<Seed>();
        var visual = new GameObject("Visual").transform;
        visual.SetParent(go.transform, false);
        Part(PrimitiveType.Sphere, "Husk", visual, Vector3.zero, new Vector3(0.95f, 1.1f, 0.95f), Mat("Seed", new Color(1f, 0.82f, 0.4f), 0.6f, null, null, new Color(0.9f, 0.55f, 0.12f)));
        Part(PrimitiveType.Sphere, "Leaflet", visual, new Vector3(0.15f, 0.62f, 0f), new Vector3(0.35f, 0.12f, 0.2f), Mat("Leaf", new Color(0.4f, 0.78f, 0.32f), 0.4f, null, null, new Color(0.05f, 0.15f, 0.03f)), new Vector3(0f, 0f, -30f));
        seed.visual = visual;
        var light = new GameObject("Glow").AddComponent<Light>();
        light.transform.SetParent(go.transform, false);
        light.transform.localPosition = new Vector3(0f, 0f, -1f);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.8f, 0.4f);
        light.intensity = 2f;
        light.range = 4f;
        return seed;
    }
}
