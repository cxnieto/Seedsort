using UnityEngine;

public class Sway : MonoBehaviour
{
    Vector2 start;

    void Start() => start = ((RectTransform)transform).anchoredPosition;

    void Update()
    {
        ((RectTransform)transform).anchoredPosition = start + Vector2.up * (Mathf.Sin(Time.unscaledTime * 1.3f) * 6f);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 0.9f) * 0.8f);
    }
}
