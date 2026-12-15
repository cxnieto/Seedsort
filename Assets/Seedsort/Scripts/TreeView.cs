using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TreeView : MonoBehaviour
{
    public NodeView template;
    public Transform sprout;
    public float spacingX = 1.5f, spacingY = 1.55f;
    public Vector3 rootPosition = new(0f, 0f, 0f);

    readonly Dictionary<SeedTree.Node, NodeView> views = new();
    readonly List<NodeView> dying = new();
    Ui ui;
    RectTransform labels;
    Camera cam;

    public void Bind(Ui canvas, RectTransform labelLayer)
    {
        ui = canvas;
        labels = labelLayer;
        cam = Camera.main;
    }

    public Vector3 Position(SeedTree.Node node) => views.TryGetValue(node, out var v) ? v.transform.position : transform.TransformPoint(rootPosition);

    public NodeView View(SeedTree.Node node) => views.TryGetValue(node, out var v) ? v : null;

    public Vector3 SlotPosition(SeedTree.Node parent, bool left)
    {
        if (parent == null) return transform.TransformPoint(rootPosition);
        Vector3 p = views[parent].transform.localPosition;
        return transform.TransformPoint(p + new Vector3(left ? -spacingX * 0.6f : spacingX * 0.6f, -spacingY, 0f));
    }

    public void Clear()
    {
        foreach (var v in views.Values)
        {
            if (v.label) Destroy(v.label.gameObject);
            Destroy(v.gameObject);
        }
        views.Clear();
    }

    public void Sync(SeedTree tree)
    {
        var layout = tree.Layout();
        var gone = new List<SeedTree.Node>();
        foreach (var kv in views)
            if (!layout.ContainsKey(kv.Key)) gone.Add(kv.Key);
        foreach (var n in gone)
        {
            views[n].dying = true;
            views.Remove(n);
        }
        foreach (var kv in layout)
        {
            if (!views.TryGetValue(kv.Key, out var view))
            {
                view = Instantiate(template, transform);
                view.gameObject.SetActive(true);
                view.label = ui.Label(labels, "", 34, Vector2.zero, Vector2.zero, new Color(0.24f, 0.14f, 0.06f), true);
                view.label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                Vector3 start = rootPosition + new Vector3(kv.Value.x * spacingX, -kv.Value.depth * spacingY, 0f);
                if (kv.Key.Parent != null && views.TryGetValue(kv.Key.Parent, out var pv)) start = pv.transform.localPosition;
                view.transform.localPosition = start;
                views[kv.Key] = view;
            }
            view.target = rootPosition + new Vector3(kv.Value.x * spacingX, -kv.Value.depth * spacingY, 0f);
            view.label.text = kv.Key.Value.ToString();
        }
        foreach (var kv in views) kv.Value.parent = kv.Key.Parent != null && views.TryGetValue(kv.Key.Parent, out var p) ? p : null;
    }

    public Bounds Extent()
    {
        var b = new Bounds(transform.TransformPoint(rootPosition), Vector3.one * 2f);
        foreach (var v in views.Values) b.Encapsulate(transform.TransformPoint(v.target));
        return b;
    }

    void LateUpdate()
    {
        if (sprout)
        {
            float x = 0f;
            foreach (var v in views.Values) if (!v.parent) x = v.transform.position.x;
            var p = sprout.position;
            sprout.position = new Vector3(Mathf.Lerp(p.x, x, 1f - Mathf.Exp(-Time.deltaTime * 6f)), p.y, p.z);
        }
        if (!cam || !labels) return;
        foreach (var v in views.Values) Place(v);
        foreach (Transform child in transform)
            if (child.TryGetComponent(out NodeView nv) && nv.dying && nv.label) Place(nv);
    }

    void Place(NodeView v)
    {
        Vector3 screen = cam.WorldToScreenPoint(v.transform.position + Vector3.back * 0.5f);
        v.label.rectTransform.anchoredPosition = new Vector2(screen.x / Screen.width * ui.Root.rect.width, screen.y / Screen.height * ui.Root.rect.height);
        float s = v.transform.localScale.x;
        v.label.rectTransform.localScale = Vector3.one * Mathf.Clamp01(s) * Mathf.Clamp(9f / Mathf.Max(4f, cam.orthographic ? cam.orthographicSize : 9f), 0.6f, 1.2f);
    }
}
