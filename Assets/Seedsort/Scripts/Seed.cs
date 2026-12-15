using UnityEngine;

public class Seed : MonoBehaviour
{
    public Transform visual;
    public Vector3 target;
    float bob, shake;

    public void Snap(Vector3 position)
    {
        transform.position = target = position;
    }

    public void Shake() => shake = 1f;

    void Update()
    {
        transform.position = Vector3.Lerp(transform.position, target, 1f - Mathf.Exp(-Time.deltaTime * 12f));
        bob += Time.deltaTime;
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3f);
        visual.localPosition = new Vector3(Mathf.Sin(shake * 40f) * shake * 0.25f, Mathf.Sin(bob * 4f) * 0.08f, 0f);
        visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
    }
}
