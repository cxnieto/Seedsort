using UnityEngine;

/// Lays a page on the table: it fades in and settles, also while the game is stopped.
[RequireComponent(typeof(CanvasGroup))]
public class PageIn : MonoBehaviour
{
    const float Seconds = 0.18f;
    CanvasGroup all;
    float t;

    void Awake() { all = GetComponent<CanvasGroup>(); Show(); }

    void Update()
    {
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / Seconds);
        Show();
        if (t >= 1f) Destroy(this);
    }

    void Show()
    {
        float k = 1f - (1f - t) * (1f - t);
        all.alpha = k;
        ((RectTransform)transform).anchoredPosition = Save.Calm ? Vector2.zero : new Vector2(0f, -34f * (1f - k));
    }
}
