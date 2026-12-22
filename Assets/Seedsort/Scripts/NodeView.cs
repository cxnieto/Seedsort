using UnityEngine;
using UnityEngine.UI;

public class NodeView : MonoBehaviour
{
    const int Segments = 14;

    public SpriteRenderer pod;
    public LineRenderer branch;
    public Sprite normal, root, found;
    [System.NonSerialized] public Text label;
    [System.NonSerialized] public Vector3 target;
    [System.NonSerialized] public NodeView parent;
    [System.NonSerialized] public bool dying, isRoot;

    float grow, pulse, shake, phase;
    Vector3 shakeDir;
    readonly Vector3[] points = new Vector3[Segments];

    void Awake()
    {
        phase = Random.value * 10f;
        branch.positionCount = Segments;
        branch.transform.SetParent(transform.parent, false);
    }

    void OnDestroy()
    {
        if (branch) Destroy(branch.gameObject);
    }

    public void Pulse() => pulse = 1f;

    public void Shake()
    {
        shake = 1f;
        shakeDir = Random.insideUnitCircle.normalized;
    }

    void Update()
    {
        grow = Mathf.MoveTowards(grow, dying ? 0f : 1f, Time.deltaTime * (dying ? 3f : 2.2f));
        if (dying && grow <= 0f)
        {
            if (label) Destroy(label.gameObject);
            Destroy(gameObject);
            return;
        }
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 1.2f);
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 4f);
        transform.localPosition = Vector3.Lerp(transform.localPosition, target, 1f - Mathf.Exp(-Time.deltaTime * 8f)) + (Vector3)(shakeDir * (Mathf.Sin(shake * 40f) * shake * 0.08f));
        float s = Mathf.SmoothStep(0f, 1f, grow) * (1f + Mathf.Sin(Mathf.Min(1f, pulse * 2f) * Mathf.PI) * 0.25f);
        transform.localScale = Vector3.one * Mathf.Max(0.001f, s);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 0.8f + phase) * 3f);
        pod.sprite = pulse > 0f ? found : isRoot ? root : normal;
        Branch();
    }

    void Branch()
    {
        Vector3 from = transform.position, to = parent ? parent.transform.position : from + Vector3.up * 1.7f;
        if (!parent)
        {
            float k = Mathf.SmoothStep(0f, 1f, grow);
            to = from + (to - from) * k;
        }
        Vector3 a = from + Vector3.up * 0.62f, b = parent ? new Vector3(from.x, (from.y + to.y) * 0.5f + 0.2f, 0f) : (from + to) * 0.5f + Vector3.right * 0.12f, c = to;
        if (parent)
        {
            Vector3 side = b - to;
            side.z = 0f;
            c = to + side.normalized * (0.52f * parent.transform.localScale.x);
        }
        for (int i = 0; i < Segments; i++)
        {
            float t = i / (Segments - 1f);
            Vector3 p = Vector3.Lerp(Vector3.Lerp(a, b, t), Vector3.Lerp(b, c, t), t);
            p.z = 0.2f;
            points[i] = p;
        }
        branch.SetPositions(points);
        float width = (parent ? 0.12f : 0.16f) * Mathf.SmoothStep(0f, 1f, grow);
        branch.widthMultiplier = width;
    }
}
