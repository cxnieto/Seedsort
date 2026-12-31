using System;
using UnityEngine;

/// Something put on the page with the hand: it waits its turn, comes down big and stays.
public class Press : MonoBehaviour
{
    public float after, from = 2.2f;
    public Action landed;
    Vector3 size;
    float t;

    void Start() { size = transform.localScale; transform.localScale = Vector3.zero; }

    void Update()
    {
        if ((after -= Time.unscaledDeltaTime) > 0f) return;
        t = Mathf.Min(1f, t + Time.unscaledDeltaTime / 0.16f);
        transform.localScale = size * (Save.Calm ? 1f : Mathf.Lerp(from, 1f, t * t));
        if (t < 1f) return;
        landed?.Invoke();
        Destroy(this);
    }
}
