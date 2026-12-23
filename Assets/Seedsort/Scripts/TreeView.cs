using System.Collections.Generic;
using Seeds.Core;
using UnityEngine;

/// Draws the tree of a lesson and finds the seed under the pointer.
public class TreeView : MonoBehaviour
{
    [SerializeField] NodeView seed;
    [SerializeField] SpriteRenderer slotLeft, slotRight, ring;
    [SerializeField] Transform tape;
    [SerializeField] float spacingX = 1.75f, spacingY = 1.95f;

    readonly Dictionary<Node, NodeView> views = new();
    Ui ui;
    RectTransform labels;
    Camera cam;
    Node at;
    bool slots;
    float wide = 1f;

    public Node Lit { get; private set; }
    public IEnumerable<Node> Nodes => views.Keys;

    public void Bind(Ui canvas, RectTransform layer, Camera camera) => (ui, labels, cam) = (canvas, layer, camera);

    public Vector3 Position(Node n) => n != null && views.TryGetValue(n, out var v) ? transform.TransformPoint(v.Target) : transform.position;
    public NodeView View(Node n) => n != null && views.TryGetValue(n, out var v) ? v : null;

    /// Where the question is about, and whether to draw where a seed would fit.
    public void Ask(Node n, bool spots) => (at, slots) = (n, spots);

    public void Light(Node n)
    {
        if (n == Lit) return;
        if (View(Lit) is { } old) old.Lit = false;
        Lit = n;
        if (View(n) is { } now) now.Lit = true;
    }

    public void Clear()
    {
        foreach (var v in views.Values) if (v) Destroy(v.gameObject);
        views.Clear();
        Lit = at = null;
        slots = false;
    }

    public void Sync(Seeds.Core.Tree tree, Kind kind, bool notes)
    {
        var layout = Seeds.Core.Tree.Layout(tree.root);
        // a wide tree is drawn a little tighter
        wide = Mathf.Lerp(1f, 0.74f, Mathf.InverseLerp(9f, 18f, layout.Count));
        foreach (var n in new List<Node>(views.Keys)) if (!layout.ContainsKey(n)) { views[n].Dying = true; if (Lit == n) Lit = null; views.Remove(n); }
        foreach (var (n, p) in layout)
        {
            var place = new Vector3(p.x * spacingX * wide, -p.depth * spacingY, 0f);
            if (!views.TryGetValue(n, out var v))
            {
                v = Instantiate(seed, transform);
                v.Label = ui.Label(labels, "", 50, Ui.BottomLeft, Vector2.zero, new Vector2(140f, 80f), Ui.Ink, Ui.Face.Hand);
                v.Note = ui.Label(labels, "", 26, Ui.BottomLeft, Vector2.zero, new Vector2(80f, 40f), Ui.Stamp, Ui.Face.Typed);
                v.Label.rectTransform.pivot = v.Note.rectTransform.pivot = Ui.Middle;
                v.transform.localPosition = n.parent != null && views.TryGetValue(n.parent, out var up) ? up.Target : place;
                views[n] = v;
            }
            v.Target = place;
            v.Show(n, kind, notes);
        }
        foreach (var (n, v) in views) v.Up = n.parent != null && views.TryGetValue(n.parent, out var up) ? up : null;
    }

    public Bounds Extent()
    {
        var b = new Bounds(transform.position, Vector3.one * 2f);
        foreach (var v in views.Values) b.Encapsulate(transform.TransformPoint(v.Target));
        return b;
    }

    public Node Pick(Vector2 screen)
    {
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 20f));
        Node best = null;
        float near = 0.95f;
        foreach (var (n, v) in views) { float d = Vector2.Distance(v.transform.position, w); if (d < near) (near, best) = (d, n); }
        return best;
    }

    /// The closest seed that way, to choose without a mouse.
    public void Step(Vector2 way)
    {
        if (Lit == null || !views.ContainsKey(Lit)) { foreach (var n in views.Keys) if (n.parent == null) { Light(n); return; } return; }
        Vector2 from = views[Lit].Target;
        Node best = null;
        float cost = float.MaxValue;
        foreach (var (n, v) in views)
        {
            Vector2 d = (Vector2)v.Target - from;
            float along = Vector2.Dot(d, way), off = Mathf.Abs(Vector2.Dot(d, new Vector2(way.y, -way.x)));
            if (n == Lit || along < 0.1f) continue;
            float c = along + off * (way.x == 0f ? 0.5f : 1.6f);
            if (c < cost) (cost, best) = (c, n);
        }
        if (best != null) Light(best);
    }

    void LateUpdate()
    {
        float x = 0f;
        foreach (var (n, v) in views) if (n.parent == null) x = v.transform.position.x;
        var p = tape.position;
        tape.position = new Vector3(Mathf.Lerp(p.x, x + 0.06f, 1f - Mathf.Exp(-Time.deltaTime * 6f)), transform.position.y + 1.45f, p.z);
        tape.gameObject.SetActive(views.Count > 0);
        bool here = at != null && views.ContainsKey(at);
        Slot(slotLeft, here && slots && at.left == null, true);
        Slot(slotRight, here && slots && at.right == null, false);
        ring.color = Ui.Fade(Color.white, Mathf.MoveTowards(ring.color.a, here ? 1f : 0f, Time.deltaTime * 5f));
        if (here) { ring.transform.position = Vector3.Lerp(ring.transform.position, views[at].transform.position, 1f - Mathf.Exp(-Time.deltaTime * 14f)); ring.transform.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 4f) * 0.03f); }
        foreach (Transform child in transform) if (child.TryGetComponent(out NodeView v)) Place(v);
    }

    void Slot(SpriteRenderer slot, bool show, bool left)
    {
        if (show) slot.transform.position = transform.TransformPoint(views[at].Target + new Vector3((left ? -0.55f : 0.55f) * spacingX, -spacingY, 0f));
        slot.color = Ui.Fade(Color.white, Mathf.MoveTowards(slot.color.a, show && Save.Spots ? 0.9f : 0f, Time.deltaTime * 4f));
        slot.transform.localRotation = Quaternion.Euler(0f, 0f, Time.time * 20f);
    }

    void Place(NodeView v)
    {
        if (!v.Label) return;
        Vector3 s = cam.WorldToViewportPoint(v.transform.position);
        var canvas = ui.Root.rect;
        var pos = new Vector2(s.x * canvas.width, s.y * canvas.height + 4f);
        float k = Mathf.Clamp(7f / Mathf.Max(4f, cam.orthographicSize), 0.5f, 1.25f) * (Save.Big ? 1.2f : 1f);
        v.Label.rectTransform.anchoredPosition = pos;
        v.Label.rectTransform.localScale = Vector3.one * (Mathf.Clamp01(v.transform.localScale.x) * k);
        v.Note.rectTransform.anchoredPosition = pos + new Vector2(62f, 34f) * k;
        v.Note.rectTransform.localScale = Vector3.one * k;
    }
}
