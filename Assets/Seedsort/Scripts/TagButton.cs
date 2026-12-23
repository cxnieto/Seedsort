using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class TagButton : Button
{
    [System.NonSerialized] public RectTransform face;
    [System.NonSerialized] public Text label;
    [System.NonSerialized] public bool hoverSelect = true, sheet;
    /// Chosen with the keyboard while the pointer is somewhere else.
    public bool Marked { get; set; }
    float lift, press;
    bool lit, held;

    public override void OnPointerEnter(PointerEventData e)
    {
        base.OnPointerEnter(e);
        if (hoverSelect && interactable && EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public override void OnPointerDown(PointerEventData e)
    {
        base.OnPointerDown(e);
        held = true;
        press = 1f;
    }

    public override void OnPointerUp(PointerEventData e)
    {
        base.OnPointerUp(e);
        held = false;
    }

    public override void OnSubmit(BaseEventData e)
    {
        press = 1f;
        base.OnSubmit(e);
    }

    public override void OnSelect(BaseEventData e)
    {
        base.OnSelect(e);
        lit = true;
    }

    public override void OnDeselect(BaseEventData e)
    {
        base.OnDeselect(e);
        lit = false;
    }

    public void Flash() => press = 1f;

    protected override void OnDisable()
    {
        base.OnDisable();
        lit = held = false;
        press = lift = 0f;
    }

    void Update()
    {
        if (!face) return;
        float dt = Time.unscaledDeltaTime;
        lift = Mathf.MoveTowards(lift, (lit || Marked || !hoverSelect && IsHighlighted()) && interactable ? 1f : 0f, dt * 6f);
        press = held ? 1f : Mathf.MoveTowards(press, 0f, dt * 6f);
        face.anchoredPosition = sheet ? new Vector2(0f, lift * 7f - press * 5f) : new Vector2(lift * 10f, -press * 5f);
        face.localRotation = Quaternion.Euler(0f, 0f, sheet ? lift * -0.7f : lift * 2f - press * 1f);
        if (targetGraphic) targetGraphic.color = !interactable ? Ui.Fade(Color.white, 0.45f) : sheet ? Color.Lerp(Color.white, new Color(1f, 0.9f, 0.66f), lift) : Color.white;
    }
}
