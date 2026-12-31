using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class Ui
{
    public static readonly Color Paper = Hex(0xF3EAD3), PaperDark = Hex(0xE0D0AC), Ink = Hex(0x2E2A26), Sepia = Hex(0x7A5230), Sage = Hex(0x9DB37A),
        Moss = Hex(0x5E7C35), Ochre = Hex(0xD9A441), Rose = Hex(0xC9576A), Indigo = Hex(0x4A6A99), Stamp = Hex(0xB23A2E);

    public static readonly Vector2 TopLeft = new(0f, 1f), TopRight = new(1f, 1f), Top = new(0.5f, 1f), Middle = new(0.5f, 0.5f), Bottom = new(0.5f, 0f), BottomLeft = new(0f, 0f);

    public enum Face { Title, Typed, Hand, Italic }

    public readonly RectTransform Root;
    readonly Font title, typed, hand, italic;

    static Color Hex(int rgb) => new((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);

    public static Color Fade(Color c, float alpha) => new(c.r, c.g, c.b, alpha);

    public Ui()
    {
        title = Resources.Load<Font>("Fonts/IMFellEnglishSC-Regular");
        italic = Resources.Load<Font>("Fonts/IMFellEnglish-Italic");
        typed = Resources.Load<Font>("Fonts/CourierPrime-Bold");
        hand = Resources.Load<Font>("Fonts/Caveat");
        var go = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Root = (RectTransform)go.transform;
    }

    static readonly System.Collections.Generic.Dictionary<string, Sprite> made = new();

    public static Sprite Sprite(string name, float border = 0f)
    {
        string key = name + border;
        if (made.TryGetValue(key, out var old) && old) return old;
        var tex = Resources.Load<Texture2D>("UI/" + name);
        return made[key] = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Middle, 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
    }

    /// The drawings around the tree: one plate for every chapter and the last one for the cover.
    public static Sprite Plate(int i)
    {
        string key = "plate" + i;
        if (made.TryGetValue(key, out var old) && old) return old;
        var tex = Resources.Load<Texture2D>("Pages/" + i);
        return made[key] = UnityEngine.Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Middle, tex.height / 14f, 0, SpriteMeshType.FullRect);
    }

    public RectTransform Box(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = new Vector2(at.x, -at.y);
        rect.sizeDelta = size;
        return rect;
    }

    public RectTransform Screen(string name)
    {
        var rect = Box(Root, name, Middle, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    public Image Picture(Transform parent, Sprite sprite, Vector2 anchor, Vector2 at, Vector2 size, Color? tint = null)
    {
        var image = Box(parent, sprite ? sprite.name : "Fill", anchor, at, size).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = tint ?? Color.white;
        image.raycastTarget = false;
        if (sprite && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        return image;
    }

    public Image Cover(Transform parent, Color color)
    {
        var image = Picture(parent, null, Middle, Vector2.zero, new Vector2(6000f, 6000f), color);
        image.raycastTarget = true;
        return image;
    }

    public Text Label(Transform parent, string text, int size, Vector2 anchor, Vector2 at, Vector2 box, Color color, Face face = Face.Title, TextAnchor align = TextAnchor.MiddleCenter)
    {
        var label = Box(parent, "Label", anchor, at, box).gameObject.AddComponent<Text>();
        label.text = L.T(text);
        label.font = face switch { Face.Title => title, Face.Typed => typed, Face.Hand => hand, _ => italic };
        label.fontSize = size;
        label.color = color;
        label.alignment = align;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        (label.resizeTextForBestFit, label.resizeTextMinSize, label.resizeTextMaxSize) = (true, 14, size);
        label.lineSpacing = face == Face.Typed ? 0.9f : 1f;
        return label;
    }

    public TagButton Tag(Transform parent, string text, Vector2 anchor, Vector2 at, string paint, UnityAction action, float scale = 1f)
    {
        var root = Box(parent, text, anchor, at, new Vector2(420f, 100f) * scale);
        var face = Box(root, "Face", Middle, Vector2.zero, root.sizeDelta);
        var image = Picture(face, Sprite("tag_" + paint), Middle, Vector2.zero, root.sizeDelta);
        image.raycastTarget = true;
        var button = root.gameObject.AddComponent<TagButton>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.None;
        button.face = face;
        button.label = Label(face, text, Mathf.RoundToInt(46 * scale), Middle, new Vector2(22f * scale, 2f), new Vector2(310f, 84f) * scale, Ink);
        button.onClick.AddListener(Sfx.Click);
        button.onClick.AddListener(action);
        return button;
    }

    public RectTransform Card(Transform parent, Vector2 anchor, Vector2 at, Vector2 size, string sprite = "card")
    {
        var image = Picture(parent, Sprite(sprite, 44f), anchor, at, size);
        image.raycastTarget = true;
        return image.rectTransform;
    }

    /// A sheet of paper that can be chosen: whatever goes on it moves with it.
    public TagButton Sheet(Transform parent, Vector2 at, Vector2 size, UnityAction action, string sprite = "card")
    {
        var root = Box(parent, "Sheet", TopLeft, at, size);
        var face = Box(root, "Face", Middle, Vector2.zero, size);
        var image = Picture(face, Sprite(sprite, 44f), Middle, Vector2.zero, size);
        image.raycastTarget = true;
        var b = root.gameObject.AddComponent<TagButton>();
        (b.targetGraphic, b.transition, b.face, b.sheet) = (image, Selectable.Transition.None, face, true);
        b.onClick.AddListener(Sfx.Click);
        if (action != null) b.onClick.AddListener(action);
        return b;
    }

    public Image[] Flowers(Transform parent, Vector2 anchor, Vector2 at, int on, float size, int of = 3)
    {
        var all = new Image[of];
        for (int i = 0; i < of; i++) all[i] = Picture(parent, Sprite(i < on ? "flower_on" : "flower_off"), anchor, at + Vector2.right * ((anchor.x == 0.5f ? i - (of - 1) * 0.5f : i) * size * 1.05f), Vector2.one * size);
        return all;
    }
}
