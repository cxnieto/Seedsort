using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class SeedsortBuilder
{
    const string Root = "Assets/Seedsort", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Herbarium.unity";

    [MenuItem("Seedsort/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        Particle("M_Leaf", "leaf_fx");
        Particle("M_Blot", "blot");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.transform.position = new Vector3(0f, -2f, -20f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.953f, 0.918f, 0.827f);
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = false;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        Backdrop(cam);

        var tree = new GameObject("Tree").AddComponent<TreeView>();
        tree.template = NodeTemplate();
        tree.slotLeft = Sprite("Slot Left", "slot", tree.transform, 3);
        tree.slotRight = Sprite("Slot Right", "slot", tree.transform, 3);
        tree.slotLeft.color = tree.slotRight.color = Color.clear;
        tree.tape = Sprite("Tape", "tape", null, 6).transform;
        tree.tape.position = new Vector3(0f, 1.75f, 0f);
        tree.tape.rotation = Quaternion.Euler(0f, 0f, -6f);

        var seed = new GameObject("Seed").AddComponent<Seed>();
        seed.visual = Sprite("Visual", "seed", seed.transform, 8).transform;

        var grove = new GameObject("Seedsort").AddComponent<Grove>();
        grove.view = tree;
        grove.seed = seed;
        grove.cam = cam;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Seedsort";
        PlayerSettings.bundleVersion = "2.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Seedsort: herbarium built. Press Play.");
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

    static float WorldSize(string file) => file switch
    {
        "seed" => 1.1f,
        "slot" => 1.3f,
        "tape" => 1.1f,
        _ when file.StartsWith("pod_") => 1.6f,
        _ when file.StartsWith("wash") => 9f,
        _ => 0f
    };

    static void ImportArt()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources", Root + "/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
            string file = Path.GetFileNameWithoutExtension(path);
            float size = WorldSize(file);
            bool paper = file == "paper";
            importer.textureType = size > 0f ? TextureImporterType.Sprite : TextureImporterType.Default;
            if (size > 0f)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                importer.spritePixelsPerUnit = tex ? Mathf.Max(tex.width, tex.height) / size : 200f;
            }
            importer.mipmapEnabled = paper || size > 0f;
            importer.alphaIsTransparency = !paper;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = paper ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    static Material Transparent(string shader, string name, Texture tex)
    {
        var m = new Material(Shader.Find(shader)) { name = name };
        m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        return m;
    }

    static void Particle(string name, string tex)
    {
        string path = $"{Root}/Resources/FX/{name}.mat";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(Transparent("Universal Render Pipeline/Particles/Unlit", name, AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Resources/FX/{tex}.png")), path);
    }

    static Sprite Art(string file) =>
        AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/{file}.png") ?? AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Resources/UI/{file}.png");

    static SpriteRenderer Sprite(string name, string file, Transform parent, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        if (parent) r.transform.SetParent(parent, false);
        r.sprite = Art(file);
        r.sortingOrder = order;
        return r;
    }

    static void Backdrop(Camera cam)
    {
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = "Paper";
        quad.transform.SetParent(cam.transform, false);
        quad.transform.localPosition = new Vector3(0f, 0f, 60f);
        var paper = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_Paper" };
        paper.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/paper.png"));
        AssetDatabase.CreateAsset(paper, Gen + "/M_Paper.mat");
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = paper;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.sortingOrder = -20;
        var backdrop = quad.AddComponent<Backdrop>();
        backdrop.cam = cam;
        backdrop.paper = r;

        var decor = new GameObject("Washes").transform;
        decor.SetParent(cam.transform, false);
        decor.localPosition = new Vector3(0f, 0f, 50f);
        backdrop.decor = decor;
        (string file, Vector2 at, float scale, float spin, float alpha)[] washes =
        {
            ("wash0", new Vector2(-10.5f, 5.6f), 1.3f, 12f, 0.55f),
            ("wash1", new Vector2(11f, -5.4f), 1.2f, -18f, 0.5f),
            ("wash2", new Vector2(9.5f, 6.4f), 0.8f, 40f, 0.35f),
            ("wash0", new Vector2(-8.5f, -6.6f), 0.7f, -70f, 0.35f)
        };
        foreach (var w in washes)
        {
            var s = Sprite(w.file, w.file, decor, -10);
            s.transform.localPosition = w.at;
            s.transform.localRotation = Quaternion.Euler(0f, 0f, w.spin);
            s.transform.localScale = Vector3.one * w.scale;
            s.color = new Color(1f, 1f, 1f, w.alpha);
        }
    }

    static NodeView NodeTemplate()
    {
        var node = new GameObject("Node Template").AddComponent<NodeView>();
        node.pod = node.gameObject.AddComponent<SpriteRenderer>();
        node.pod.sortingOrder = 2;
        node.normal = Art("pod_sage");
        node.root = Art("pod_ochre");
        node.found = Art("pod_indigo");
        node.pod.sprite = node.normal;
        var line = new GameObject("Branch").AddComponent<LineRenderer>();
        line.transform.SetParent(node.transform, false);
        line.useWorldSpace = true;
        line.textureMode = LineTextureMode.Stretch;
        line.numCapVertices = 4;
        line.alignment = LineAlignment.View;
        line.shadowCastingMode = ShadowCastingMode.Off;
        line.sortingOrder = 1;
        line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.8f), new Keyframe(0.5f, 1f), new Keyframe(1f, 1.25f));
        var ink = Transparent("Universal Render Pipeline/Unlit", "M_Ink", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/ink.png"));
        AssetDatabase.CreateAsset(ink, Gen + "/M_Ink.mat");
        line.sharedMaterial = ink;
        node.branch = line;
        node.gameObject.SetActive(false);
        return node;
    }
}
