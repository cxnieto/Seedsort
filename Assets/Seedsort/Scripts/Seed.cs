using UnityEngine;

public class Seed : MonoBehaviour
{
    public Transform visual;
    public Vector3 target;
    float bob, shake;

    public void Snap(Vector3 position) => transform.position = target = position;

    public void Shake() => shake = 1f;

    void Update()
    {
        transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-Time.deltaTime * 12f));
        bob += Time.deltaTime;
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3f);
        visual.localPosition = new Vector3(Mathf.Sin(shake * 40f) * shake * 0.25f, Mathf.Sin(bob * 3f) * 0.07f, 0f);
        visual.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(bob * 2.2f) * 7f + Mathf.Sin(shake * 40f) * shake * 12f);
    }
}
