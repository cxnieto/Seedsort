using Seeds.Core;
using UnityEngine;
using UnityEngine.UI;

/// One seed of the tree on the paper, with the branch that holds it.
public class NodeView : MonoBehaviour
{
    const int Segments = 14;

    [SerializeField] SpriteRenderer pod;
    [SerializeField] LineRenderer branch;
    [Tooltip("Plain, root, touched, red, black, letter")] [SerializeField] Sprite[] looks;

    public Text Label { get; set; }
    public Text Note { get; set; }
    public Vector3 Target { get; set; }
    public NodeView Up { get; set; }
    public bool Dying { get; set; }
    public bool Lit { get; set; }

    Node node;
    float grow, pulse, shake, phase, lift;
    Vector3 shakeDir;
    readonly Vector3[] points = new Vector3[Segments];
    readonly SpriteRenderer[] sprigs = new SpriteRenderer[2];

    void Awake()
    {
        phase = Random.value * 10f;
        branch.positionCount = Segments;
        branch.transform.SetParent(transform.parent, false);
        for (int i = 0; i < sprigs.Length; i++)
        {
            sprigs[i] = new GameObject("Leaf").AddComponent<SpriteRenderer>();
            sprigs[i].transform.SetParent(branch.transform, false);
            (sprigs[i].sprite, sprigs[i].sortingOrder) = (Ui.Sprite("sprig" + Random.Range(0, 3)), branch.sortingOrder);
        }
    }

    void OnDestroy()
    {
        if (branch) Destroy(branch.gameObject);
        if (Label) Destroy(Label.gameObject);
        if (Note) Destroy(Note.gameObject);
    }

    public void Show(Node n, Kind kind, bool notes)
    {
        node = n;
        Label.text = n.text != null ? n.text.ToUpperInvariant() : n.value.ToString();
        int lean = notes ? Seeds.Core.Tree.Lean(n) : 0;
        Note.text = !notes ? "" : lean > 0 ? "+" + lean : lean.ToString();
        pod.sprite = looks[kind == Kind.RedBlack ? n.red ? 3 : 4 : kind == Kind.Trie ? n.end ? 1 : 5 : n.mark ? 1 : n.parent == null && kind != Kind.Walk ? 1 : 0];
        Label.color = kind == Kind.RedBlack ? Color.Lerp(Color.white, Ui.Paper, 0.5f) : Ui.Ink;
    }

    public void Pulse() => pulse = 1f;
    public void Shake() { shake = 1f; shakeDir = Random.insideUnitCircle.normalized; }

    void Update()
    {
        grow = Mathf.MoveTowards(grow, Dying ? 0f : 1f, Time.deltaTime * (Dying ? 3f : 2.2f));
        if (Dying && grow <= 0f) { Destroy(gameObject); return; }
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 1.2f);
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 4f);
        lift = Mathf.MoveTowards(lift, Lit ? 1f : 0f, Time.deltaTime * 7f);
        transform.localPosition = Vector3.Lerp(transform.localPosition, Target, 1f - Mathf.Exp(-Time.deltaTime * 6f)) + shakeDir * (Mathf.Sin(shake * 40f) * shake * 0.08f);
        float s = Mathf.SmoothStep(0f, 1f, grow) * (1f + Mathf.Sin(Mathf.Min(1f, pulse * 2f) * Mathf.PI) * 0.25f + lift * 0.14f);
        transform.localScale = Vector3.one * Mathf.Max(0.001f, s);
        transform.localRotation = Quaternion.Euler(0f, 0f, Save.Calm ? 0f : Mathf.Sin(Time.time * 0.8f + phase) * 3f);
        pod.color = Color.Lerp(Color.white, new Color(1f, 0.86f, 0.55f), Mathf.Max(lift * 0.7f, pulse));
        Branch();
    }

    void Branch()
    {
        Vector3 from = transform.position, to = Up ? Up.transform.position : from + Vector3.up * 1.7f;
        if (!Up) to = from + (to - from) * Mathf.SmoothStep(0f, 1f, grow);
        Vector3 a = from + Vector3.up * 0.62f, b = Up ? new Vector3(from.x, (from.y + to.y) * 0.5f + 0.2f, 0f) : (from + to) * 0.5f + Vector3.right * 0.12f, c = to;
        if (Up)
        {
            Vector3 side = b - to;
            side.z = 0f;
            c = to + side.normalized * (0.52f * Up.transform.localScale.x);
        }
        for (int i = 0; i < Segments; i++)
        {
            float t = i / (Segments - 1f);
            Vector3 p = Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
            p.z = 0.2f;
            points[i] = p;
        }
        branch.SetPositions(points);
        // two leaves on every branch, one to each side, that open once it has grown
        for (int i = 0; i < sprigs.Length; i++)
        {
            int at = i == 0 ? 5 : 9;
            float side = i == 0 ? 1f : -1f, open = Mathf.SmoothStep(0f, 1f, grow * 2f - 1f), sway = Save.Calm ? 0f : Mathf.Sin(Time.time * 1.1f + phase + i * 2f) * 5f;
            Vector3 way = points[at + 1] - points[at - 1];
            sprigs[i].enabled = Up;
            sprigs[i].transform.SetPositionAndRotation(points[at], Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg - 90f + side * 58f + sway));
            sprigs[i].transform.localScale = Vector3.one * (open * (0.34f + phase % 1f * 0.1f));
        }
        branch.widthMultiplier = (Up ? 0.12f : 0.16f) * Mathf.SmoothStep(0f, 1f, grow);
    }
}
