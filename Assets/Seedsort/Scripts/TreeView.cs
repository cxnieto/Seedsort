using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TreeView : MonoBehaviour
{
    public NodeView template;
    public SpriteRenderer slotLeft, slotRight;
    public Transform tape;
    public float spacingX = 1.75f, spacingY = 1.95f;

    readonly Dictionary<SeedTree.Node, NodeView> views = new();
    Ui ui;
    RectTransform labels;
    Camera cam;
    SeedTree.Node slotNode;
    bool slotsOn;

    public void Bind(Ui canvas, RectTransform labelLayer)
    {
        ui = canvas;
        labels = labelLayer;
        cam = Camera.main;
    }

    Vector3 Local(float x, int depth) => new(x * spacingX, -depth * spacingY, 0f);

    public Vector3 Position(SeedTree.Node node) => node != null && views.TryGetValue(node, out var v) ? transform.TransformPoint(v.target) : transform.position;

    public NodeView View(SeedTree.Node node) => node != null && views.TryGetValue(node, out var v) ? v : null;

    public Vector3 SlotPosition(SeedTree.Node parent, bool left)
    {
        if (parent == null || !views.ContainsKey(parent)) return transform.position;
        return transform.TransformPoint(views[parent].target + new Vector3(left ? -spacingX * 0.55f : spacingX * 0.55f, -spacingY, 0f));
    }

    public void ShowSlots(SeedTree.Node node, bool on)
    {
        slotNode = node;
        slotsOn = on && node != null;
    }

    public void Clear()
    {
        foreach (var v in views.Values)
        {
            if (v.label) Destroy(v.label.gameObject);
            Destroy(v.gameObject);
        }
        views.Clear();
        slotsOn = false;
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
                view.label = ui.Label(labels, "", 50, Ui.BottomLeft, Vector2.zero, new Vector2(140f, 80f), Ui.Ink, Ui.Face.Hand);
                view.label.rectTransform.pivot = Ui.Middle;
                view.transform.localPosition = kv.Key.Parent != null && views.TryGetValue(kv.Key.Parent, out var pv) ? pv.target : Local(kv.Value.x, kv.Value.depth);
                views[kv.Key] = view;
            }
            view.target = Local(kv.Value.x, kv.Value.depth);
            view.isRoot = kv.Key.Parent == null;
            view.label.text = kv.Key.Value.ToString();
        }
        foreach (var kv in views) kv.Value.parent = kv.Key.Parent != null && views.TryGetValue(kv.Key.Parent, out var p) ? p : null;
    }

    public Bounds Extent()
    {
        var b = new Bounds(transform.position, Vector3.one * 2f);
        foreach (var v in views.Values) b.Encapsulate(transform.TransformPoint(v.target));
        return b;
    }

    void LateUpdate()
    {
        if (tape)
        {
            float x = 0f;
            foreach (var v in views.Values) if (!v.parent) x = v.transform.position.x;
            var p = tape.position;
            tape.position = new Vector3(Mathf.Lerp(p.x, x + 0.06f, 1f - Mathf.Exp(-Time.deltaTime * 6f)), transform.position.y + 1.45f, p.z);
            tape.gameObject.SetActive(views.Count > 0);
        }
        UpdateSlot(slotLeft, slotsOn && slotNode.Left == null && views.ContainsKey(slotNode), true);
        UpdateSlot(slotRight, slotsOn && slotNode.Right == null && views.ContainsKey(slotNode), false);
        if (!cam || !labels) return;
        foreach (var v in views.Values) Place(v);
        foreach (Transform child in transform)
            if (child.TryGetComponent(out NodeView nv) && nv.dying && nv.label) Place(nv);
    }

    void UpdateSlot(SpriteRenderer slot, bool show, bool left)
    {
        if (show) slot.transform.position = SlotPosition(slotNode, left);
        float alpha = Mathf.MoveTowards(slot.color.a, show ? 0.9f : 0f, Time.deltaTime * 4f);
        slot.color = Ui.Fade(Color.white, alpha);
        slot.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 20f);
    }

    void Place(NodeView v)
    {
        Vector3 view = cam.WorldToViewportPoint(v.transform.position);
        var canvas = ui.Root.rect;
        v.label.rectTransform.anchoredPosition = new Vector2(view.x * canvas.width, view.y * canvas.height + 4f);
        v.label.rectTransform.localScale = Vector3.one * Mathf.Clamp01(v.transform.localScale.x) * Mathf.Clamp(7f / Mathf.Max(4f, cam.orthographicSize), 0.55f, 1.25f);
    }
}
