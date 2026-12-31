using System;
using System.Collections.Generic;
using System.Linq;
using Seeds.Core;
using UnityEngine;
using UnityEngine.UI;
using Face = Ui.Face;

/// Every page of the book. A page is made when it opens and thrown away when it closes.
public class Screens
{
    readonly Game game;
    readonly Ui ui = new();
    readonly RectTransform labels;
    readonly Camera cam;

    RectTransform page, play, over, tray;
    Action back;
    TagButton[] tags = Array.Empty<TagButton>();
    Text task, subject, about, progress, strip, trail, carried, facts, typed;
    Image clock;
    Image[] leaves;
    float shake, why;
    int chapter, number;
    bool sure, retold, padTags;
    string open;

    static Profile Me => Save.Me;
    public int Chosen { get; private set; }

    public Screens(Game game, Camera cam)
    {
        this.game = game;
        this.cam = cam;
        labels = ui.Screen("Labels");
        game.View.Bind(ui, labels, cam);
        carried = ui.Label(labels, "", 40, Ui.BottomLeft, Vector2.zero, new Vector2(120f, 70f), Ui.Ink, Face.Hand);
        carried.rectTransform.pivot = Ui.Middle;
        ui.Root.gameObject.AddComponent<Ticker>().tick = Tick;
    }

    void Tick()
    {
        if (!strip) return;
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3f);
        var r = (RectTransform)strip.transform.parent;
        r.anchoredPosition = new Vector2(Mathf.Sin(shake * 40f) * shake * 12f, r.anchoredPosition.y);
        if (why > 0f && (why -= Time.deltaTime) <= 0f) Ask();
    }

    public void Back() => back?.Invoke();

    RectTransform Open(Action goBack)
    {
        foreach (var r in new[] { page, play, over }) if (r) UnityEngine.Object.Destroy(r.gameObject);
        play = over = null;
        strip = null;
        carried.text = "";
        page = ui.Screen("Page");
        page.gameObject.AddComponent<CanvasGroup>();
        back = goBack;
        return page;
    }

    static void Focus(RectTransform screen, Selectable first)
    {
        screen.gameObject.AddComponent<MenuFocus>().first = first.gameObject;
        if (UnityEngine.EventSystems.EventSystem.current) UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    /// A page that covers the drawing.
    RectTransform Leaf(string title, Action goBack, out TagButton bye)
    {
        // a page written again, with another chapter or another answer, does not come in again
        bool again = open == title;
        var p = Time.timeScale > 0f ? Open(goBack) : Over(goBack);
        open = title;
        ui.Cover(p, Ui.Fade(Ui.Paper, 0.97f));
        var s = ui.Box(p, "Leaf", Ui.Middle, Vector2.zero, new Vector2(1920f, 1080f));
        if (!again) s.gameObject.AddComponent<PageIn>();
        ui.Label(s, title, 78, Ui.Top, new Vector2(0f, 26f), new Vector2(1000f, 100f), Ui.Ink);
        ui.Picture(s, null, Ui.Top, new Vector2(0f, 128f), new Vector2(620f, 3f), Ui.Sepia);
        ui.Flowers(s, Ui.TopRight, new Vector2(-250f, 44f), 1, 60f, 1);
        ui.Label(s, Me.Flowers + " / 180", 34, Ui.TopRight, new Vector2(-60f, 48f), new Vector2(180f, 54f), Ui.Ink, Face.Typed, TextAnchor.MiddleLeft);
        bye = ui.Tag(s, "Back", Ui.TopLeft, new Vector2(50f, 40f), "paper", () => goBack(), 0.62f);
        return s;
    }

    /// A page on top of a lesson that waits.
    RectTransform Over(Action goBack)
    {
        if (over) { over.gameObject.SetActive(false); UnityEngine.Object.Destroy(over.gameObject); }
        over = ui.Screen("Over");
        over.gameObject.AddComponent<CanvasGroup>();
        back = goBack;
        return over;
    }

    // ---- the cover ----------------------------------------------------------------------------------

    public void Title()
    {
        sure = false;
        open = null;
        var p = Open(null);
        var s = ui.Box(p, "Cover", Ui.Middle, Vector2.zero, new Vector2(1920f, 1080f));
        ui.Picture(s, Ui.Sprite("logo"), Ui.TopLeft, new Vector2(84f, 40f), new Vector2(800f, 260f)).gameObject.AddComponent<Sway>();
        ui.Label(s, "a herbarium of ordered roots", 42, Ui.TopLeft, new Vector2(140f, 312f), new Vector2(760f, 56f), Ui.Sepia, Face.Italic, TextAnchor.MiddleLeft);
        float y = 392f;
        TagButton Add(string text, string paint, string note, Action go)
        {
            var b = ui.Tag(s, text, Ui.TopLeft, new Vector2(130f, y), paint, () => go(), 0.86f);
            if (note != "") ui.Label(s, note, 30, Ui.TopLeft, new Vector2(520f, y + 14f), new Vector2(440f, 60f), Ui.Sepia, Face.Italic, TextAnchor.MiddleLeft);
            y += 91f;
            return b;
        }
        var first = Add("Herbarium", "manila", L.F("{0} of 180 flowers", Me.Flowers), Herbarium);
        Add("The Grove", "sage", Me.grove > 0 ? L.F("{0} tasks at your best", Me.grove) : "how long can your roots last?", GrovePage);
        Add("Plate of the day", "manila", Me.dailyDay == Game.Today ? L.F("{0} points today", Me.dailyBest) : "a new one every morning", DayPage);
        Add("Greenhouse", "sage", L.F("{0} of 8 in full bloom", Me.Grown), Greenhouse);
        Add("Free garden", "sage", "plant what you like", game.Garden);
        Add("Trophies", "paper", Me.feats.Count + " / 30", Trophies);
        var low = ui.Tag(s, "Options", Ui.TopLeft, new Vector2(130f, y), "paper", () => Options(0), 0.6f);
        ui.Tag(s, "Quit", Ui.TopLeft, new Vector2(400f, y), "paper", game.Quit, 0.6f);
        ui.Label(p, "A game by Christian Xavier Nieto", 26, Ui.Bottom, new Vector2(130f, -26f), new Vector2(700f, 40f), Ui.Sepia, Face.Typed);
        Focus(p, first);
    }

    void Home() => game.Menu();

    // ---- the herbarium ------------------------------------------------------------------------------

    void Herbarium()
    {
        for (int c = 7; c >= 0; c--) if (Me.ChapterOpen(c) && (Me.In(c) > 0 || c == 0)) { chapter = c; break; }
        while (chapter < 7 && Me.ChapterOpen(chapter + 1) && Enumerable.Range(Profile.First[chapter], Profile.Size(chapter)).All(i => Me.flowers[i] > 0)) chapter++;
        Chapter();
    }

    void Chapter()
    {
        var s = Leaf("The Herbarium", Home, out var bye);
        for (int i = 0; i < 8; i++)
        {
            int c = i;
            bool open = Me.ChapterOpen(c);
            var b = ui.Sheet(s, new Vector2(54f + i * 228f, 156f), new Vector2(218f, 92f), () => { if (open) { chapter = c; Chapter(); } else Sfx.Wrong(); }, c == chapter ? "card_down" : "card");
            ui.Label(b.face, game.Book.chapters[c].title, 32, Ui.Top, new Vector2(0f, 10f), new Vector2(182f, 44f), open ? Ui.Ink : Ui.Fade(Ui.Ink, 0.4f));
            ui.Label(b.face, open ? Me.In(c) + " / " + Profile.Size(c) * 3 : "closed", 22, Ui.Top, new Vector2(0f, 50f), new Vector2(194f, 30f), Ui.Sepia, Face.Typed);
        }
        var card = game.Book.chapters[chapter];
        ui.Label(s, card.text, 36, Ui.Top, new Vector2(170f, 262f), new Vector2(1400f, 54f), Ui.Sepia, Face.Italic);
        // the plant of the chapter grows with it
        int g = Me.Growth(chapter);
        ui.Picture(s, card.growth[Mathf.Max(0, g - 1)], Ui.TopLeft, new Vector2(40f, 330f), new Vector2(450f, 600f), g == 0 ? Ui.Fade(Color.white, 0.18f) : Color.white);
        ui.Label(s, card.plant, 42, Ui.TopLeft, new Vector2(60f, 936f), new Vector2(410f, 54f), Ui.Ink);
        ui.Label(s, g == 0 ? "not sown yet" : g == 4 ? "in full bloom" : L.F("{0} of {1} flowers", Me.In(chapter), Profile.Size(chapter) * 3), 28, Ui.TopLeft, new Vector2(60f, 988f), new Vector2(410f, 40f), Ui.Sepia, Face.Italic);
        TagButton first = null;
        int n = Profile.Size(chapter);
        for (int i = 0; i < n; i++)
        {
            int p = Profile.First[chapter] + i;
            bool open = Me.Open(p);
            var plate = game.Book.Plate(p);
            var b = ui.Sheet(s, new Vector2(510f + i % 4 * 340f, 336f + i / 4 * 346f), new Vector2(326f, 330f), () => { if (open) game.Open(p); else Sfx.Wrong(); });
            ui.Label(b.face, "PL. " + global::Herbarium.Roman(p + 1), 24, Ui.TopLeft, new Vector2(24f, 18f), new Vector2(180f, 32f), Ui.Sepia, Face.Typed, TextAnchor.MiddleLeft);
            if (open) Sketch(b.face, plate.line); else ui.Label(b.face, "?", 110, Ui.Top, new Vector2(0f, 60f), new Vector2(200f, 130f), Ui.Fade(Ui.Ink, 0.2f), Face.Hand);
            ui.Label(b.face, plate.title, 32, Ui.Top, new Vector2(0f, 206f), new Vector2(286f, 44f), open ? Ui.Ink : Ui.Fade(Ui.Ink, 0.5f));
            ui.Flowers(b.face, Ui.Top, new Vector2(0f, 252f), Me.flowers[p], 50f);
            if (open && (first == null || Me.flowers[p] == 0)) first = b;
        }
        Focus(page, first ? first : bye);
    }

    /// A little drawing of the tree the plate starts with.
    void Sketch(Transform on, string line)
    {
        var l = new Lesson(line.Split('|')[0], () => null);
        var at = Seeds.Core.Tree.Layout(l.tree.root);
        if (at.Count == 0) return;
        float wide = Mathf.Max(1f, at.Values.Max(p => p.x) - at.Values.Min(p => p.x)), tall = Mathf.Max(1, at.Values.Max(p => p.depth));
        float sx = Mathf.Min(44f, 250f / wide), sy = Mathf.Min(40f, 118f / tall), size = Mathf.Clamp(sx * 0.95f, 15f, 30f);
        Vector2 P(Node n) => new(at[n].x * sx, 68f + at[n].depth * sy);
        foreach (var n in at.Keys) if (n.parent != null)
        {
            Vector2 a = P(n.parent) + Vector2.up * size * 0.5f, b = P(n) + Vector2.up * size * 0.5f, d = b - a;
            var twig = ui.Picture(on, null, Ui.Top, Vector2.zero, new Vector2(d.magnitude, 2.4f), Ui.Fade(Ui.Ink, 0.7f)).rectTransform;
            twig.pivot = Ui.Middle;
            twig.anchoredPosition = new Vector2((a.x + b.x) / 2f, -(a.y + b.y) / 2f);
            twig.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }
        foreach (var n in at.Keys) ui.Picture(on, Ui.Sprite(l.kind == Kind.RedBlack ? n.red ? "pod_rose" : "pod_ink" : l.kind == Kind.Trie ? n.end ? "pod_ochre" : "pod_paper" : n.parent == null ? "pod_ochre" : "pod_sage"), Ui.Top, P(n) - Vector2.up * size * 0.25f, Vector2.one * size * 1.5f);
    }

    // ---- the other ways -----------------------------------------------------------------------------

    void Invite(string title, Sprite picture, string text, string best, Action go)
    {
        var s = Leaf(title, Home, out _);
        var c = ui.Card(s, Ui.Top, new Vector2(0f, 190f), new Vector2(1240f, 700f));
        ui.Picture(c, picture, Ui.TopLeft, new Vector2(60f, 60f), new Vector2(435f, 580f));
        ui.Label(c, text, 40, Ui.TopLeft, new Vector2(530f, 90f), new Vector2(640f, 270f), Ui.Ink, Face.Italic, TextAnchor.UpperLeft);
        ui.Label(c, best, 38, Ui.TopLeft, new Vector2(530f, 380f), new Vector2(640f, 60f), Ui.Sepia, Face.Typed, TextAnchor.MiddleLeft);
        Focus(page, ui.Tag(c, "Start", Ui.TopLeft, new Vector2(530f, 480f), "sage", () => go(), 1.1f));
    }

    void GrovePage() => Invite("The Grove", game.Book.chapters[5].growth[3], "Task after task against the sand glass, and every few of them another kind of tree. You have three leaves. A slip or a long pause takes one.", L.F("Best: {0} tasks", Me.grove), game.Grove);
    void DayPage() => Invite("Plate of the day", game.Book.chapters[7].growth[3], "Three short lessons with three different trees, the same for everybody. A thousand points, less the slips and the time.", L.F("Best today: {0}", Me.dailyDay == Game.Today ? Me.dailyBest : 0), game.Day);

    void Greenhouse()
    {
        var s = Leaf("The Greenhouse", Home, out var bye);
        for (int r = 0; r < 2; r++) ui.Picture(s, Ui.Sprite("shelf"), Ui.Top, new Vector2(0f, 536f + r * 440f), new Vector2(1700f, 60f));
        for (int i = 0; i < 8; i++)
        {
            var c = game.Book.chapters[i];
            int g = Me.Growth(i);
            float x = 160f + i % 4 * 420f, y = i / 4 * 440f;
            // the pots are drawn 45 pixels above the end of the picture
            ui.Picture(s, c.growth[Mathf.Max(0, g - 1)], Ui.TopLeft, new Vector2(x + 20f, 166f + y), new Vector2(315f, 420f), g == 0 ? Ui.Fade(Color.white, 0.16f) : Color.white);
            ui.Label(s, c.plant, 34, Ui.TopLeft, new Vector2(x - 10f, 600f + y), new Vector2(230f, 42f), Ui.Ink, Face.Title, TextAnchor.MiddleLeft);
            ui.Label(s, Me.In(i) + "/" + Profile.Size(i) * 3, 26, Ui.TopLeft, new Vector2(x + 226f, 602f + y), new Vector2(120f, 40f), Ui.Sepia, Face.Typed, TextAnchor.MiddleRight);
        }
        ui.Label(s, "Every plant grows with the flowers of its chapter", 30, Ui.TopLeft, new Vector2(330f, 52f), new Vector2(330f, 74f), Ui.Sepia, Face.Italic, TextAnchor.MiddleLeft);
        Focus(page, bye);
    }

    void Trophies()
    {
        var s = Leaf("Trophies", Home, out var bye);
        for (int i = 0; i < Feats.All.Length; i++)
        {
            var f = Feats.All[i];
            bool won = Me.feats.Contains(i);
            var row = ui.Picture(s, null, Ui.TopLeft, new Vector2(60f + i % 3 * 604f, 158f + i / 3 * 80f), new Vector2(590f, 72f), won ? new Color(0.82f, 0.84f, 0.62f, 0.75f) : Ui.Fade(Ui.PaperDark, 0.45f)).transform;
            ui.Flowers(row, Ui.TopLeft, new Vector2(10f, 8f), won ? 1 : 0, 56f, 1);
            ui.Label(row, f.Name, 30, Ui.TopLeft, new Vector2(80f, 2f), new Vector2(380f, 38f), Ui.Ink, Face.Title, TextAnchor.MiddleLeft);
            ui.Label(row, f.Text, 24, Ui.TopLeft, new Vector2(80f, 38f), new Vector2(500f, 30f), Ui.Sepia, Face.Italic, TextAnchor.MiddleLeft);
            if (!won) ui.Label(row, Mathf.Min(f.Now(Me), f.Goal) + "/" + f.Goal, 22, Ui.TopRight, new Vector2(-12f, 6f), new Vector2(130f, 30f), Ui.Sepia, Face.Typed, TextAnchor.MiddleRight);
        }
        ui.Label(s, L.F("{0} lessons, {1} answers, {2} slips. {3} right in a row at your best.", Me.lessons, Me.answers, Me.slips, Me.streak), 28, Ui.Top, new Vector2(0f, 984f), new Vector2(1500f, 44f), Ui.Sepia, Face.Typed);
        Focus(page, bye);
    }

    void Options(int at)
    {
        bool waiting = Time.timeScale <= 0f;
        var s = Leaf("Options", waiting ? Pause : Home, out _);
        var rows = new List<TagButton>();
        void Row(string name, string value, Action go)
        {
            int i = rows.Count;
            var b = ui.Sheet(s, new Vector2(460f, 158f + i * 88f), new Vector2(1000f, 82f), () => { go(); Options(i); });
            ui.Label(b.face, name, 36, Ui.TopLeft, new Vector2(40f, 12f), new Vector2(600f, 54f), Ui.Ink, Face.Title, TextAnchor.MiddleLeft);
            ui.Label(b.face, value, 32, Ui.TopRight, new Vector2(-44f, 12f), new Vector2(300f, 54f), Ui.Indigo, Face.Typed, TextAnchor.MiddleRight);
            rows.Add(b);
        }
        static float Step(float v) => v > 0.95f ? 0f : Mathf.Round((v + 0.1f) * 10f) / 10f;
        static string On(bool v) => v ? "On" : "Off";
        Row("Music", Mathf.RoundToInt(Save.Music * 100f) + "%", () => { Save.Music = Step(Save.Music); Sfx.Levels(); });
        Row("Sound", Mathf.RoundToInt(Save.Sound * 100f) + "%", () => { Save.Sound = Step(Save.Sound); Sfx.Levels(); });
        Row("Show the empty spots", On(Save.Spots), () => Save.Spots = !Save.Spots);
        Row("Bigger numbers", On(Save.Big), () => Save.Big = !Save.Big);
        Row("Less movement", On(Save.Calm), () => Save.Calm = !Save.Calm);
        Row("Language", L.Spanish ? "Español" : "English", () => { L.Spanish = !L.Spanish; retold = waiting; });
        Row("Full screen", On(Screen.fullScreen), () => Screen.fullScreen = !Screen.fullScreen);
        Row("Follow the screen (VSync)", On(Save.Sync), () => Save.Sync = !Save.Sync);
        if (!waiting) Row("Erase progress", sure ? "Sure?" : "", () => { if (sure) Save.Clear(); sure = !sure; });
        ui.Label(s, "Fonts: IM Fell English, Courier Prime and Caveat (OFL)", 24, Ui.Top, new Vector2(0f, 960f), new Vector2(1200f, 40f), Ui.Sepia, Face.Typed);
        Focus(waiting ? over : page, rows[at]);
    }

    // ---- a lesson -----------------------------------------------------------------------------------

    public void Play()
    {
        Open(null);
        UnityEngine.Object.Destroy(page.gameObject);
        page = null;
        play = ui.Screen("Lesson");
        var l = game.Lesson;
        var card = ui.Card(play, Ui.TopRight, new Vector2(-46f, 34f), new Vector2(600f, 292f), "label");
        card.localRotation = Quaternion.Euler(0f, 0f, 1f);
        string head = game.Mode switch { Game.Way.Plate => "PL. " + global::Herbarium.Roman(game.Plate + 1) + "  ·  " + L.T(game.Book.Plate(game.Plate).title), Game.Way.Grove => L.T("The Grove") + "  ·  " + L.T(Kinds[(int)l.kind]), _ => L.F("Lesson {0} of 3", game.Part + 1) + "  ·  " + L.T(Kinds[(int)l.kind]) };
        ui.Label(card, head, 25, Ui.TopLeft, new Vector2(40f, 32f), new Vector2(516f, 38f), Ui.Sepia, Face.Typed, TextAnchor.MiddleLeft);
        ui.Picture(card, null, Ui.TopLeft, new Vector2(40f, 72f), new Vector2(512f, 2f), Ui.Sepia);
        task = ui.Label(card, "", 42, Ui.TopLeft, new Vector2(40f, 78f), new Vector2(340f, 70f), Ui.Ink, Face.Title, TextAnchor.MiddleLeft);
        subject = ui.Label(card, "", 78, Ui.TopRight, new Vector2(-62f, 74f), new Vector2(200f, 86f), Ui.Indigo, Face.Hand, TextAnchor.MiddleRight);
        about = ui.Label(card, "", 27, Ui.TopLeft, new Vector2(40f, 150f), new Vector2(512f, 66f), Ui.Ink, Face.Italic, TextAnchor.UpperLeft);
        ui.Picture(card, null, Ui.TopLeft, new Vector2(40f, 222f), new Vector2(512f, 2f), Ui.Sepia);
        progress = ui.Label(card, "", 24, Ui.TopLeft, new Vector2(40f, 226f), new Vector2(512f, 38f), Ui.Sepia, Face.Typed, TextAnchor.MiddleLeft);
        leaves = null;
        clock = null;
        if (game.Mode == Game.Way.Grove)
        {
            leaves = Enumerable.Range(0, 3).Select(i => ui.Picture(play, Ui.Sprite("leaf_full"), Ui.TopLeft, new Vector2(50f + i * 92f, 36f), new Vector2(84f, 112f))).ToArray();
            ui.Picture(play, null, Ui.TopLeft, new Vector2(52f, 164f), new Vector2(270f, 14f), Ui.Fade(Ui.Ink, 0.16f));
            clock = ui.Picture(play, null, Ui.TopLeft, new Vector2(52f, 164f), new Vector2(270f, 14f), Ui.Moss);
        }
        ui.Tag(play, "Pause", Ui.TopLeft, new Vector2(40f, leaves == null ? 34f : 196f), "paper", () => { if (Time.timeScale > 0f) game.Pause(); }, 0.5f).hoverSelect = false;
        tray = ui.Box(play, "Tags", Ui.Bottom, new Vector2(0f, -40f), new Vector2(1800f, 110f));
        var band = ui.Picture(play, null, Ui.Bottom, new Vector2(0f, -158f), new Vector2(980f, 58f), Ui.Fade(Ui.Paper, 0.86f));
        strip = ui.Label(band.transform, "", 34, Ui.Middle, Vector2.zero, new Vector2(940f, 54f), Ui.Ink, Face.Italic);
        trail = ui.Label(play, "", 46, Ui.BottomLeft, new Vector2(50f, -40f), new Vector2(1820f, 70f), Ui.Indigo, Face.Hand);
        carried.transform.SetAsLastSibling();
        tags = Array.Empty<TagButton>();
        Hud();
    }

    public static readonly string[] Kinds = { "Search tree", "Search tree", "Level tree", "Heap", "Red and black", "Words" };

    static (string name, string text) About(string doing) => doing switch
    {
        "plant" => ("Plant", "find the empty spot where it belongs"),
        "find" => ("Find", "find it, or the place that proves it is not here"),
        "least" => ("The smallest", "find the smallest seed of the tree"),
        "most" => ("The biggest", "find the biggest seed of the tree"),
        "next" => ("Next after", "find the smallest one that is bigger"),
        "before" => ("Just before", "find the biggest one that is smaller"),
        "prune" => ("Prune", "cut it out. If it has two branches, somebody takes its place"),
        "take" => ("Take the top", "take the smallest one and tidy up"),
        "count" => ("Count", "how many words begin like that"),
        "in" => ("In order", "left side, the seed, right side"),
        "pre" => ("Seed first", "the seed, left side, right side"),
        "post" => ("Seed last", "left side, right side, the seed"),
        "level" => ("Row by row", "from the top down, left to right"),
        "reverse" => ("Backwards", "right side, the seed, left side"),
        _ => ("", "")
    };

    static string AboutPlant(Kind k) => k switch { Kind.Avl => "put it in its place and keep the tree straight", Kind.Heap => "put it at the end and let it climb", Kind.RedBlack => "it is red: see what the tree needs", Kind.Trie => "letter by letter, from the root", _ => "find the empty spot where it belongs" };

    /// Puts the question of the moment on the page.
    public void Ask()
    {
        why = 0f;
        var l = game.Lesson;
        var q = l.Now;
        if (q == null || !strip) return;
        var (name, text) = About(l.doing);
        task.text = L.T(name);
        about.text = L.T(l.doing == "plant" ? AboutPlant(l.kind) : l.kind == Kind.Trie && l.doing == "find" ? "is this word in the tree?" : text);
        subject.text = l.subject.ToUpperInvariant();
        strip.color = Ui.Ink;
        strip.text = q.ask == null ? "" : L.F(q.ask, q.arg);
        strip.transform.parent.gameObject.SetActive(strip.text != "");
        var want = q.Taps ? Array.Empty<string>() : q.tags;
        if (padTags == Controls.OnPad && tags.Length == want.Length && tags.Select(t => t.name).SequenceEqual(want)) return;
        foreach (var t in tags) UnityEngine.Object.Destroy(t.gameObject);
        bool sides = q.tags == Lesson.Sides;
        padTags = Controls.OnPad;
        float scale = want.Length > 3 ? 0.94f : 0.88f, step = want.Length > 3 ? 412f : 400f;
        tags = want.Select((w, i) =>
        {
            int k = i;
            string key = padTags ? sides ? new[] { "‹  ", "A  ", "" }[i] : "" : sides ? new[] { "‹ A  ", "S  ", "" }[i] : i + 1 + "  ";
            var b = ui.Tag(tray, w, Ui.Middle, new Vector2((i - (want.Length - 1) * 0.5f) * step, 0f), sides && i == 1 ? "manila" : i % 2 == 0 || sides ? "paper" : "manila", () => game.Pick(k), scale);
            b.label.text = key + L.T(w) + (sides && i == 2 ? padTags ? "  ›" : "  D ›" : "");
            b.hoverSelect = false;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            return b;
        }).ToArray();
        Chosen = 0;
        if (!sides) Move(0);
    }

    public void Move(int by)
    {
        if (tags.Length == 0) return;
        Chosen = (Chosen + by + tags.Length) % tags.Length;
        for (int i = 0; i < tags.Length; i++) tags[i].Marked = i == Chosen && by != 0;
    }

    public void Press(int i) { if (i < tags.Length) tags[i].Flash(); }

    public void Why(string text)
    {
        if (!strip) return;
        strip.transform.parent.gameObject.SetActive(true);
        strip.text = text;
        strip.color = Ui.Stamp;
        shake = 1f;
        why = 3.2f;
    }

    public void Hud()
    {
        var l = game.Lesson;
        if (!progress) return;
        progress.text = game.Mode == Game.Way.Grove ? L.F("{0} tasks done", game.Done) : L.F("task {0} of {1}", Mathf.Min(l.task, Mathf.Max(1, Tasks)), Tasks) + "     " + L.F("slips {0}", l.mistakes + (game.Mode == Game.Way.Day ? game.DaySlips : 0));
        if (leaves == null) return;
        for (int i = 0; i < 3; i++) leaves[i].sprite = Ui.Sprite(i < game.Leaves ? "leaf_full" : "leaf_lost");
        clock.rectTransform.sizeDelta = new Vector2(270f * Mathf.Clamp01(game.Left), 14f);
        clock.color = game.Left < 0.3f ? Ui.Stamp : Ui.Moss;
    }

    int Tasks => game.Lesson.tasks > 0 ? game.Lesson.tasks : game.Lesson.kind == Kind.Walk ? 2 : 3;

    public void Trail() { if (trail) trail.text = string.Join("   ", game.Lesson.trail.Select(n => n.Label)); }
    public void Carry(string text) => carried.text = text == null ? "" : text;

    public void Follow(Vector3 world)
    {
        if (carried.text == "") return;
        Vector3 v = cam.WorldToViewportPoint(world);
        carried.rectTransform.anchoredPosition = new Vector2(v.x * ui.Root.rect.width, v.y * ui.Root.rect.height - 4f);
        carried.rectTransform.localScale = Vector3.one * Mathf.Clamp(7f / Mathf.Max(4f, cam.orthographicSize), 0.5f, 1.25f);
    }

    public void Pause()
    {
        open = null;
        Over(game.Resume);
        ui.Cover(over, Ui.Fade(Ui.Paper, 0.75f));
        var c = ui.Card(over, Ui.Middle, Vector2.zero, new Vector2(640f, 746f));
        c.gameObject.AddComponent<PageIn>();
        ui.Label(c, "A pause", 78, Ui.Top, new Vector2(0f, 40f), new Vector2(540f, 100f), Ui.Ink);
        var first = ui.Tag(c, "Go on", Ui.Top, new Vector2(0f, 170f), "sage", game.Resume);
        ui.Tag(c, "Start again", Ui.Top, new Vector2(0f, 296f), "manila", game.Again);
        ui.Tag(c, "Options", Ui.Top, new Vector2(0f, 422f), "paper", () => Options(0));
        ui.Tag(c, "Close the book", Ui.Top, new Vector2(0f, 548f), "paper", game.Menu);
        Focus(over, first);
    }

    /// True when the lesson has to be written again, because the language is another one.
    public bool Resume()
    {
        if (over) UnityEngine.Object.Destroy(over.gameObject);
        (over, back, open) = (null, null, null);
        PlayerPrefs.Save();
        bool r = retold;
        retold = false;
        return r;
    }

    // ---- the end ------------------------------------------------------------------------------------

    public void Results()
    {
        var l = game.Lesson;
        var mode = game.Mode;
        var p = Open(null);
        int stars = l.Stars;
        var c = ui.Card(p, Ui.Middle, new Vector2(-440f, 0f), new Vector2(900f, 960f));
        string title = mode == Game.Way.Grove ? "The grove rests" : mode == Game.Way.Day ? "Until tomorrow" : stars == 0 ? "Not pressed yet" : stars == 3 ? "A perfect plate" : "Pressed and dried";
        ui.Label(c, title, 72, Ui.Top, new Vector2(0f, 40f), new Vector2(800f, 90f), Ui.Ink);
        ui.Picture(c, null, Ui.Top, new Vector2(0f, 134f), new Vector2(520f, 3f), Ui.Sepia);
        float y = 160f;
        c.gameObject.AddComponent<PageIn>();
        if (mode == Game.Way.Plate)
        {
            // the flowers are pressed one by one
            ui.Flowers(c, Ui.Top, new Vector2(0f, y), 0, 150f);
            var won = ui.Flowers(c, Ui.Top, new Vector2(0f, y), 3, 150f);
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                if (i >= stars) { won[i].enabled = false; continue; }
                var f = won[i].gameObject.AddComponent<Press>();
                (f.after, f.landed) = (0.35f + i * 0.28f, () => Sfx.Petal(k));
                won[i].rectTransform.pivot = Ui.Middle;
                won[i].rectTransform.anchoredPosition += new Vector2(0f, -75f);
            }
            y += 170f;
        }
        else { ui.Label(c, mode == Game.Way.Grove ? L.F("{0} tasks", game.Done) : L.F("{0} points", game.DayScore), 92, Ui.Top, new Vector2(0f, y), new Vector2(800f, 130f), Ui.Indigo, Face.Hand); y += 140f; }
        ui.Label(c, game.More && mode != Game.Way.Plate ? "your best yet" : "", 38, Ui.Top, new Vector2(0f, y - 14f), new Vector2(700f, 48f), Ui.Stamp, Face.Italic);
        int n = Seeds.Core.Tree.Count(l.tree.root), h = Seeds.Core.Tree.Height(l.tree.root);
        string facts = mode == Game.Way.Plate ? L.F("{0} answers    {1} slips    {2} in a row", l.asked, l.mistakes, l.bestStreak) : mode == Game.Way.Day ? L.F("{0} slips    {1} seconds", game.DaySlips, (int)game.Clock) : "";
        ui.Label(c, facts, 28, Ui.Top, new Vector2(0f, y + 34f), new Vector2(820f, 40f), Ui.Sepia, Face.Typed);
        if (mode == Game.Way.Plate && l.kind is Kind.Bst or Kind.Avl or Kind.RedBlack && n > 0) ui.Label(c, L.F("{0} seeds, {1} rows deep. It could be {2}.", n, h, Seeds.Core.Tree.Best(n)), 32, Ui.Top, new Vector2(0f, y + 76f), new Vector2(820f, 44f), Ui.Ink, Face.Italic);
        y += 136f;
        // what is new: the plant that has grown, or a trophy
        for (int i = 0; i < Mathf.Min(2, game.Fresh.Count); i++)
        {
            var row = ui.Picture(c, null, Ui.TopLeft, new Vector2(80f, y + i * 74f), new Vector2(420f, 66f), new Color(0.82f, 0.84f, 0.62f, 0.75f)).transform;
            ui.Flowers(row, Ui.TopLeft, new Vector2(8f, 6f), 1, 54f, 1);
            ui.Label(row, Feats.All[game.Fresh[i]].Name, 32, Ui.TopLeft, new Vector2(74f, 6f), new Vector2(336f, 54f), Ui.Ink, Face.Title, TextAnchor.MiddleLeft);
        }
        TagButton first = null;
        float b = y + 160f;
        TagButton Add(string text, string paint, Action go) { var t = ui.Tag(c, text, Ui.TopLeft, new Vector2(80f, b), paint, () => go(), 0.94f); b += 100f; first = first ? first : t; return t; }
        if (mode == Game.Way.Plate && game.Plate + 1 < Profile.Plates && Me.Open(game.Plate + 1)) Add("Next plate", "sage", game.Next);
        Add("Again", "manila", game.Again);
        if (mode == Game.Way.Plate) Add("Herbarium", "paper", () => { int ch = Profile.ChapterOf(game.Plate); game.Menu(); chapter = ch; Chapter(); }); else Add("Close the book", "paper", game.Menu);
        if (mode != Game.Way.Plate) ui.Picture(c, game.Book.chapters[mode == Game.Way.Grove ? 5 : 7].growth[3], Ui.TopLeft, new Vector2(520f, 466f), new Vector2(330f, 440f));
        else
        {
            int ch = Profile.ChapterOf(game.Plate), g = Me.Growth(ch);
            ui.Picture(c, game.Book.chapters[ch].growth[Mathf.Max(0, g - 1)], Ui.TopLeft, new Vector2(520f, 466f), new Vector2(330f, 440f), g == 0 ? Ui.Fade(Color.white, 0.18f) : Color.white);
            if (g > game.Before) ui.Label(c, "it has grown!", 38, Ui.TopLeft, new Vector2(530f, 900f), new Vector2(310f, 44f), Ui.Stamp, Face.Italic);
            if (stars > 0) { var stamp = ui.Picture(p, Ui.Sprite("stamp"), Ui.Middle, new Vector2(500f, 380f), new Vector2(520f, 211f), Ui.Fade(Color.white, 0.8f)); stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 9f); var press = stamp.gameObject.AddComponent<Press>(); (press.after, press.landed) = (0.5f + stars * 0.28f, Sfx.Thump); }
        }
        Focus(page, first);
    }

    // ---- the free garden ----------------------------------------------------------------------------

    static readonly string[] beds = { "Search tree", "Level tree", "Red and black", "Heap" };

    public void Garden()
    {
        Open(null);
        number = 42;
        var c = ui.Card(page, Ui.TopRight, new Vector2(-40f, 34f), new Vector2(560f, 1012f));
        void Arrow(float x, string text, int by)
        {
            var b = ui.Sheet(c, new Vector2(x, 206f), new Vector2(100f, 84f), () => Set(number + by));
            ui.Label(b.face, text, 64, Ui.Middle, new Vector2(0f, 2f), new Vector2(80f, 76f), Ui.Ink, Face.Hand);
        }
        ui.Label(c, "Free garden", 58, Ui.Top, new Vector2(0f, 24f), new Vector2(500f, 74f), Ui.Ink);
        ui.Tag(c, beds[game.Bed], Ui.Top, new Vector2(0f, 104f), "manila", game.NextBed, 0.92f);
        Arrow(40f, "–", -1);
        Arrow(420f, "+", 1);
        typed = ui.Label(c, "42", 96, Ui.Top, new Vector2(0f, 198f), new Vector2(180f, 100f), Ui.Indigo, Face.Hand);
        var first = ui.Tag(c, "Plant it", Ui.Top, new Vector2(0f, 302f), "sage", () => game.PlantHere(number), 0.86f);
        ui.Tag(c, "Any seed", Ui.Top, new Vector2(0f, 394f), "sage", game.PlantAny, 0.86f);
        ui.Tag(c, game.Bed == 3 ? "Take the top" : "Prune it", Ui.Top, new Vector2(0f, 486f), "manila", () => game.PruneHere(number), 0.86f).interactable = game.Bed is 0 or 3;
        ui.Picture(c, null, Ui.Top, new Vector2(0f, 586f), new Vector2(480f, 2f), Ui.Sepia);
        facts = ui.Label(c, "", 24, Ui.TopLeft, new Vector2(40f, 596f), new Vector2(480f, 296f), Ui.Ink, Face.Typed, TextAnchor.UpperLeft);
        ui.Tag(c, "Empty", Ui.TopLeft, new Vector2(34f, 908f), "paper", game.EmptyBed, 0.58f);
        ui.Tag(c, "Back", Ui.TopRight, new Vector2(-34f, 908f), "paper", game.CloseGarden, 0.58f);
        Facts();
        Focus(page, first);
    }

    void Set(int v) { number = Mathf.Clamp(v, 1, 99); typed.text = number.ToString(); }
    public void Type(int digit) { if (digit < 0) return; int v = number * 10 + digit; Set(v > 99 ? Mathf.Max(1, digit) : v); }

    public void Facts()
    {
        if (!facts) return;
        var root = game.Lesson.tree.root;
        int n = Seeds.Core.Tree.Count(root), h = Seeds.Core.Tree.Height(root);
        string W(string how) => string.Join(" ", Seeds.Core.Tree.Walk(root, how).Select(x => x.Label));
        facts.text = n == 0 ? L.T("Nothing planted. Type a number or press the arrows.") : L.F("{0} seeds, {1} rows. Best: {2}", n, h, Seeds.Core.Tree.Best(n)) + "\n\n" + L.T("In order") + "\n" + W("in") + "\n" + L.T("Seed first") + "\n" + W("pre") + "\n" + L.T("Seed last") + "\n" + W("post") + "\n" + L.T("Row by row") + "\n" + W("level");
    }

#if UNITY_EDITOR
    public void Test(string p)
    {
        switch (p)
        {
            case "title": Title(); break;
            case "grove": GrovePage(); break;
            case "day": DayPage(); break;
            case "green": Greenhouse(); break;
            case "trophies": Trophies(); break;
            case "options": Options(0); break;
            default: chapter = int.Parse(p); Chapter(); break;
        }
    }
#endif
}
