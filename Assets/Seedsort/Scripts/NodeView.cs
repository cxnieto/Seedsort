using UnityEngine;
using UnityEngine.UI;

public class NodeView : MonoBehaviour
{
    public Transform branch, glow;
    public Text label;
    public Vector3 target;
    public NodeView parent;
    public bool dying;

    float grow, pulse, shake;
    Vector3 shakeDir;

    void Start()
    {
        if (branch) branch.SetParent(transform.parent, true);
    }

    void OnDestroy()
    {
        if (branch) Destroy(branch.gameObject);
    }

    public void Pulse() => pulse = 1f;

    public void Shake()
    {
        shake = 1f;
        shakeDir = Random.onUnitSphere;
    }

    void Update()
    {
        grow = Mathf.MoveTowards(grow, dying ? 0f : 1f, Time.deltaTime * (dying ? 3f : 2.5f));
        if (dying && grow <= 0f)
        {
            if (label) Destroy(label.gameObject);
            Destroy(gameObject);
            return;
        }
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime * 2f);
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 4f);
        transform.localPosition = Vector3.Lerp(transform.localPosition, target, 1f - Mathf.Exp(-Time.deltaTime * 8f));
        float s = Mathf.SmoothStep(0f, 1f, grow) * (1f + Mathf.Sin(pulse * Mathf.PI) * 0.35f);
        transform.localScale = Vector3.one * Mathf.Max(0.001f, s);
        transform.localRotation = Quaternion.Euler(shakeDir * Mathf.Sin(shake * 30f) * shake * 20f);
        if (glow) glow.localScale = Vector3.one * (1.25f + pulse * 0.6f);

        if (branch)
        {
            Vector3 from = transform.position;
            Vector3 to = parent ? parent.transform.position : from + Vector3.up * 1.6f;
            Vector3 mid = (from + to) * 0.5f;
            branch.position = mid + Vector3.forward * 0.3f;
            branch.up = (to - from).normalized;
            float width = (parent ? 0.2f : 0.34f) * Mathf.SmoothStep(0f, 1f, grow);
            branch.localScale = new Vector3(width, (to - from).magnitude * 0.5f, width);
        }
    }
}
