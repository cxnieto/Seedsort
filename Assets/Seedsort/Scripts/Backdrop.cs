using UnityEngine;

public class Backdrop : MonoBehaviour
{
    public Camera cam;
    public Renderer paper;
    public Transform decor;
    public float tile = 7f;

    void LateUpdate()
    {
        float h = cam.orthographicSize * 2f, w = h * cam.aspect;
        transform.localScale = new Vector3(w, h, 1f);
        if (decor) decor.localScale = Vector3.one * (cam.orthographicSize / 7f);
        Vector3 p = cam.transform.position;
        paper.sharedMaterial.SetTextureScale("_BaseMap", new Vector2(w, h) / tile);
        paper.sharedMaterial.SetTextureOffset("_BaseMap", new Vector2(p.x, p.y) / tile);
    }
}
