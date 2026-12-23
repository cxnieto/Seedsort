using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// Gives a frame to things that are not components, and tells them what the player is looking at.
public class Ticker : MonoBehaviour
{
    public Action tick;
    public Action<GameObject> chosen;
    GameObject last;

    void Update()
    {
        tick?.Invoke();
        var now = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
        if (now == last) return;
        last = now;
        if (now) chosen?.Invoke(now);
    }
}
