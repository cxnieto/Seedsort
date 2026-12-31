using System;
using System.Collections.Generic;
using System.Linq;
using Seeds.Core;
using UnityEngine;

/// Runs the lessons: asks, listens, and lets the tree change.
public class Game : MonoBehaviour
{
    enum State { Menu, Lesson, Garden, Paused, Results }
    public enum Way { Plate, Grove, Day }

    const int Cover = 8;
    const float FirstTime = 14f, LastTime = 5.5f;

    [SerializeField] Herbarium book;
    [SerializeField] TreeView view;
    [SerializeField] Seed seed;
    [SerializeField] Camera cam;
    [SerializeField] SpriteRenderer[] stains;

    public Herbarium Book => book;
    public TreeView View => view;
    public Lesson Lesson { get; private set; }
    public Way Mode { get; private set; }
    public int Plate { get; private set; }
    public int Leaves { get; private set; }
    public int Done { get; private set; }
    public float Left { get; private set; } = 1f;
    public float Clock { get; private set; }
    public int Part { get; private set; }
    public int DaySlips { get; private set; }
    public int DayScore { get; private set; }
    public bool More { get; private set; }
    public int Before { get; private set; }
    public List<int> Fresh { get; private set; } = new();
    /// The day that was on the calendar when the lesson began: midnight does not change it halfway.
    int dayOf;
    public static int Today => int.Parse(DateTime.Now.ToString("yyyyMMdd"));

    State state;
    Screens ui;
    Lesson[] day;
    Grower grower;
    Question asked;
    float rest, limit, spin;
    int noted;
    string noteDoing = "";
    Color wash = Color.white;
    SpriteRenderer sheet;
    int page = Cover;

    void Awake()
    {
        Time.timeScale = 1f;
        Sfx.Init();
        Save.Pace();
        ui = new Screens(this, cam);
        sheet = new GameObject("Plate").AddComponent<SpriteRenderer>();
        sheet.transform.SetParent(stains[0].transform.parent, false);
        (sheet.sortingOrder, sheet.color) = (-9, Ui.Fade(Color.white, 0f));
        Menu();
    }

    // ---- going around -------------------------------------------------------------------------------

    public void Menu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        Show(new Lesson("bst 50 25 75 12 37 62 88 30 70"));
        Wash(Color.white, Cover);
        ui.Title();
        Sfx.Song(book.menuSong);
    }

    void Show(Lesson l)
    {
        view.Clear();
        Lesson = l;
        seed.gameObject.SetActive(false);
        view.Sync(l.tree, l.kind, l.notes);
        view.Ask(null, false);
        asked = null;
    }

    void Wash(Color c, int drawing) => (wash, page) = (c, drawing);

    /// The old plate fades before the new one is laid down. Around a big tree it is only a ghost.
    void Turn()
    {
        var next = Ui.Plate(page);
        bool same = sheet.sprite == next;
        float most = state == State.Menu ? 0.95f : Mathf.Lerp(0.7f, 0.35f, Mathf.InverseLerp(8f, 11f, cam.orthographicSize));
        float a = Mathf.MoveTowards(sheet.color.a, same ? most : 0f, Time.unscaledDeltaTime * 2.5f);
        if (!same && a <= 0f) sheet.sprite = next;
        sheet.color = Ui.Fade(Color.white, a);
        sheet.transform.localScale = new Vector3(Mathf.Max(1f, cam.aspect * 9f / 16f), 1f, 1f);
    }

    void Begin(Lesson l, AudioClip song)
    {
        Time.timeScale = 1f;
        Show(l);
        (noted, noteDoing, rest) = (1, l.doing, 0.35f);
        state = State.Lesson;
        ui.Play();
        Sfx.Song(song);
    }

    public void Open(int plate)
    {
        (Mode, Plate, Clock, Before) = (Way.Plate, plate, 0f, Save.Me.Growth(Profile.ChapterOf(plate)));
        var c = book.chapters[Profile.ChapterOf(plate)];
        Wash(c.wash, Profile.ChapterOf(plate));
        Begin(new Lesson(book.Plate(plate).line), c.song);
    }

    public void Grove()
    {
        (Mode, Leaves, Done, Clock) = (Way.Grove, 3, 0, 0f);
        Wash(new Color(0.8f, 0.95f, 0.75f), 5);
        NextTree();
    }

    static readonly Kind[] turns = { Kind.Bst, Kind.Heap, Kind.Bst, Kind.Avl, Kind.Trie, Kind.Bst, Kind.RedBlack, Kind.Walk };

    /// After some tasks the grove changes to another kind of tree.
    void NextTree()
    {
        var k = turns[Part = Done == 0 ? 0 : (Part + 1) % turns.Length];
        int tasks = k == Kind.Bst ? 7 : k == Kind.Walk ? 2 : 4;
        grower = new Grower(UnityEngine.Random.Range(1, 999999));
        Begin(grower.Make(k, k == Kind.Bst ? 3 : k == Kind.Walk ? 7 : 5, () => tasks-- > 0, 12), book.groveSong);
        Time_();
    }

    void Time_() { limit = Mathf.Max(LastTime, FirstTime - Done * 0.22f); Left = 1f; }

    public void Day()
    {
        (Mode, Part, DaySlips, Clock) = (Way.Day, 0, 0, 0f);
        dayOf = Today;
        day = Grower.Day(dayOf);
        Wash(new Color(1f, 0.93f, 0.8f), 7);
        Begin(day[0], book.chapters[7].song);
    }

    public void Again() { if (Mode == Way.Plate) Open(Plate); else if (Mode == Way.Grove) Grove(); else Day(); }
    public void Next() => Open(Plate + 1);

    public void Pause()
    {
        state = State.Paused;
        Time.timeScale = 0f;
        ui.Pause();
    }

    public void Resume()
    {
        Time.timeScale = 1f;
        state = State.Lesson;
        if (ui.Resume()) { ui.Play(); ui.Trail(); asked = null; }
    }

    /// Nobody loses a leaf because somebody called.
    void OnApplicationFocus(bool on) { if (!on && state == State.Lesson && !Application.isEditor) Pause(); }
    void OnApplicationQuit() => Save.Write();

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---- a lesson -----------------------------------------------------------------------------------

    void Update()
    {
        Controls.Tick();
        switch (state)
        {
            case State.Menu: if (Controls.Back) ui.Back(); break;
            case State.Lesson:
                if (Controls.Pause || Controls.Lost) { Pause(); break; }
                Clock += Time.deltaTime;
                Teach();
                break;
            case State.Garden:
                if (Controls.Back) { LeaveGarden(); break; }
                Tend();
                break;
            case State.Paused: if (Controls.Back) ui.Back(); else if (Controls.Pause) Resume(); break;
        }
        Frame();
    }

    void Teach()
    {
        if (rest > 0f && (rest -= Time.deltaTime) > 0f) return;
        if (Lesson.Over) { End(); return; }
        if (Lesson.Now == null) { Lesson.Go(); Changed(); return; }
        if (asked != Lesson.Now) { asked = Lesson.Now; ui.Ask(); ui.Hud(); view.Ask(asked.at, asked.slots); view.Light(null); Carry(); }
#if UNITY_EDITOR
        if (Bot > 0f) { if ((think -= Time.deltaTime) <= 0f) { think = Bot; if (asked.Taps) Touch(asked.goal); else Pick(asked.right); } return; }
#endif
        if (Mode == Way.Grove && (Left -= Time.deltaTime / limit) <= 0f) { Left = 1f; Lesson.mistakes++; Slip("Too slow"); if (state != State.Lesson) return; }
        ui.Hud();
        int digit = Controls.Digit;
        if (asked.Taps)
        {
            if (Controls.Left) view.Step(Vector2.left);
            if (Controls.Right) view.Step(Vector2.right);
            if (Controls.Up) view.Step(Vector2.up);
            if (Controls.Low) view.Step(Vector2.down);
            if (Controls.Yes && view.Lit != null) { Touch(view.Lit); return; }
            bool click = Controls.Click(out var at);
            if (click || Controls.Moved) { var n = view.Pick(at); view.Light(n); if (click && n != null) Touch(n); }
            return;
        }
        if (asked.tags == Lesson.Sides)
        {
            if (Controls.Left) Pick(0); else if (Controls.Right) Pick(2); else if (Controls.Low || Controls.Yes) Pick(1);
            else if (digit is >= 1 and <= 3) Pick(digit - 1);
            return;
        }
        if (Controls.Left) ui.Move(-1);
        if (Controls.Right) ui.Move(1);
        if (Controls.Yes) Pick(ui.Chosen);
        else if (digit >= 1 && digit <= asked.tags.Length) Pick(digit - 1);
    }

    /// The seed that is looking for its place floats next to where it has got to.
    void Carry()
    {
        bool on = asked.slots && Lesson.doing is "plant" or "find" && asked.slots;
        if (on && !seed.gameObject.activeSelf) { seed.gameObject.SetActive(true); seed.Snap(view.Position(asked.at) + new Vector3(-1.6f, 1.7f, -1f)); }
        if (!on) { seed.gameObject.SetActive(false); ui.Carry(null); return; }
        seed.target = view.Position(asked.at) + new Vector3(-0.95f, 0.75f, -1f);
        ui.Carry(Lesson.subject);
    }

    public void Pick(int tag)
    {
        if (state != State.Lesson || rest > 0f || asked == null || asked.Taps || asked != Lesson.Now) return;
        var q = asked;
        ui.Press(tag);
        if (Lesson.Answer(tag)) Good(q); else Slip(q);
    }

    void Touch(Node n)
    {
        var q = asked;
        if (Lesson.Tap(n)) Good(q); else { view.View(n)?.Shake(); Slip(q); }
    }

    void Good(Question q)
    {
        Sfx.Step(Mathf.Min(7, Lesson.streak % 8));
        if (q.tags == Lesson.Turns) { Save.Me.turned++; Sfx.Thump(); }
        rest = q.slots && Lesson.Now != null ? 0.08f : 0.2f;
        Changed();
    }

    void Slip(Question q) => Slip(string.IsNullOrEmpty(q.one) ? L.T(q.why) : L.F(q.why, q.one, q.two));

    void Slip(string why)
    {
        Sfx.Wrong();
        if (asked?.at != null) view.View(asked.at)?.Shake();
        seed.Shake();
        ui.Why(L.T(why));
        if (Mode != Way.Grove) return;
        Leaves--;
        Fx.Leaves(view.Position(Lesson.tree.root), 6);
        if (Leaves > 0) return;
        Finish();
    }

    /// Something moved in the tree: draw it again, and count the task if it was the last thing of one.
    void Changed()
    {
        view.Sync(Lesson.tree, Lesson.kind, Lesson.notes);
        view.Ask(Lesson.Now?.at, Lesson.Now is { slots: true });
        if (Lesson.Now == null && !Lesson.Over) rest = 0.55f;
        if (Lesson.fresh != null && view.View(Lesson.fresh) is { } v) v.Pulse();
        ui.Trail();
        if (Lesson.task == noted && !Lesson.Over) return;
        // the task is done
        Save.Me.Note(Lesson.kind, noteDoing);
        Done++;
        (noted, noteDoing) = (Lesson.task, Lesson.doing);
        Sfx.Grow();
        if (Lesson.fresh != null) Fx.Leaves(view.Position(Lesson.fresh), 7);
        rest = Mathf.Max(rest, 0.45f);
        seed.gameObject.SetActive(false);
        ui.Carry(null);
        if (Mode == Way.Grove) Time_();
    }

    void End()
    {
        if (Mode == Way.Grove) { Save.Me.Close(Lesson); NextTree(); return; }
        if (Mode == Way.Day)
        {
            Save.Me.Close(Lesson);
            DaySlips += Lesson.mistakes;
            if (++Part < day.Length) { Begin(day[Part], book.chapters[7].song); return; }
        }
        Finish();
    }

    void Finish()
    {
        state = State.Results;
        view.Ask(null, false);
        view.Light(null);
        seed.gameObject.SetActive(false);
        var me = Save.Me;
        More = false;
        switch (Mode)
        {
            case Way.Plate: More = me.Book(Plate, Lesson); break;
            case Way.Grove: me.Close(Lesson); More = Done > me.grove; me.grove = Mathf.Max(me.grove, Done); break;
            default:
                DayScore = Profile.DayScore(DaySlips, Clock);
                if (me.dailyDay != dayOf) { me.dailyDay = dayOf; me.dailyBest = 0; me.dailies++; }
                More = DayScore > me.dailyBest;
                me.dailyBest = Mathf.Max(me.dailyBest, DayScore);
                break;
        }
        Fresh = Feats.Check(me);
        Save.Write();
        if (Mode == Way.Plate && Lesson.Stars > 0 || Mode != Way.Plate && More) { Sfx.Win(); Fx.Leaves(view.Extent().center, 40); } else Sfx.Lose();
        ui.Results();
    }

    // ---- the free garden ----------------------------------------------------------------------------

    public static readonly string[] Beds = { "bst", "avl", "rb", "heap" };
    public int Bed { get; private set; }
    readonly List<int> bed = new();
    readonly Queue<string> jobs = new();
    float step;

    public void Garden()
    {
        state = State.Garden;
        bed.Clear();
        jobs.Clear();
        var w = Save.Me.bed.Split(' ').Where(x => x != "").ToArray();
        Bed = w.Length > 0 ? Mathf.Max(0, Array.IndexOf(Beds, w[0])) : 0;
        foreach (string x in w.Skip(1)) bed.Add(int.Parse(x));
        Rebuild();
        Wash(new Color(0.86f, 0.95f, 1f), 0);
        ui.Garden();
        Sfx.Song(book.chapters[0].song);
    }

    void Rebuild()
    {
        Show(new Lesson(Beds[Bed] + " " + string.Join(" ", bed), () => null) { waits = true });
        Keep();
    }

    void Keep() { Save.Me.bed = Beds[Bed] + " " + string.Join(" ", bed); ui.Facts(); }
    public void NextBed() { Bed = (Bed + 1) % Beds.Length; jobs.Clear(); Rebuild(); ui.Garden(); }
    public void EmptyBed() { bed.Clear(); jobs.Clear(); Rebuild(); }
    void LeaveGarden() { Fresh = Feats.Check(Save.Me); Save.Write(); Menu(); }
    public void CloseGarden() => LeaveGarden();

    public void PlantHere(int v)
    {
        if (v < 1 || v > 99 || bed.Contains(v) || bed.Count + jobs.Count >= 24) { Sfx.Wrong(); return; }
        jobs.Enqueue("plant " + v);
    }

    public void PlantAny() { var free = Enumerable.Range(1, 99).Where(v => !bed.Contains(v) && !jobs.Contains("plant " + v)).ToList(); PlantHere(free[UnityEngine.Random.Range(0, free.Count)]); }

    public void PruneHere(int v)
    {
        if (Beds[Bed] == "heap") { if (bed.Count > 0) jobs.Enqueue("take"); else Sfx.Wrong(); return; }
        // cutting a seed out of the trees that stay level is another book, so they are only planted
        if (Beds[Bed] != "bst" || !bed.Contains(v)) { Sfx.Wrong(); return; }
        jobs.Enqueue("prune " + v);
    }

    void Tend()
    {
        ui.Type(Controls.Digit);
        if ((step -= Time.deltaTime) > 0f) return;
        step = 0.32f;
        if (Lesson.doing != "")
        {
            Lesson.Solve();
            view.Sync(Lesson.tree, Lesson.kind, Lesson.notes);
            view.Ask(Lesson.Now?.at, false);
            if (Lesson.fresh != null && view.View(Lesson.fresh) is { } v) v.Pulse();
            Sfx.Step(UnityEngine.Random.Range(0, 5));
            if (Lesson.doing == "") { Sfx.Grow(); Keep(); }
            return;
        }
        if (jobs.Count == 0) return;
        string job = jobs.Dequeue();
        var w = job.Split(' ');
        if (w[0] == "plant") { int v = int.Parse(w[1]); if (bed.Contains(v)) return; bed.Add(v); Save.Me.garden++; }
        else if (w[0] == "prune") bed.Remove(int.Parse(w[1]));
        else if (bed.Count > 0) bed.Remove(bed.Min()); else return;
        Lesson.Do(job);
        view.Sync(Lesson.tree, Lesson.kind, Lesson.notes);
    }

    // ---- the camera ---------------------------------------------------------------------------------

    void Frame()
    {
        var b = view.Extent();
        bool menu = state is State.Menu or State.Results, garden = state == State.Garden;
        // how much of the sheet is left for the tree: the cards are on the right and the tags below
        float wide = menu ? 0.5f : garden ? 0.66f : 0.92f, tall = menu ? 0.7f : 0.6f;
        float size = Mathf.Max(6.2f, (b.size.y + 3.2f) / (2f * tall), (b.size.x + 2.6f) / (2f * cam.aspect * wide));
        // a wide tree goes under the card, so it is pushed down instead of to the side
        bool crossing = !menu && !garden && b.size.x + 2.6f > size * 2f * cam.aspect * 0.6f;
        if (crossing) size = Mathf.Max(size, (b.size.y + 3.2f) / (2f * 0.52f));
        float sx = menu ? 0.24f : garden ? -0.16f : crossing ? 0f : -0.12f, sy = menu ? -0.02f : crossing ? 0.02f : 0.1f;
        var at = new Vector3(b.center.x - sx * size * 2f * cam.aspect, b.center.y + 0.3f - sy * size * 2f, -20f);
        float k = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 4f);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, k);
        cam.transform.position = Vector3.Lerp(cam.transform.position, at, k);
        Turn();
        foreach (var s in stains) s.color = Color.Lerp(s.color, new Color(wash.r, wash.g, wash.b, s.color.a), k);
        ui.Follow(seed.transform.position);
    }

#if UNITY_EDITOR
    // ---- only to try things in the editor -----------------------------------------------------------

    /// Seconds between the answers of the one who knows them all. Zero is nobody.
    public float Bot { get; set; }
    float think;
    public void TestPage(string p) => ui.Test(p);
    public void TestSlip() => Pick((asked.right + 1) % Mathf.Max(1, asked.tags?.Length ?? 1));
    public void TestAll()
    {
        var m = Save.Me;
        for (int i = 0; i < Profile.Plates; i++) m.flowers[i] = i < 37 ? 1 + (i * 5 + 2) % 3 : i < 50 ? 2 : 0;
        for (int i = 0; i < 8; i++) m.flowers[i] = 3;
        for (int i = 53; i < 60; i++) m.flowers[i] = i < 57 ? 3 : 0;
        (m.planted, m.pruned, m.found, m.walked, m.turned, m.taken, m.words, m.painted, m.answers, m.slips, m.streak, m.grove, m.dailies, m.clean, m.lessons) = (231, 24, 66, 21, 17, 12, 16, 11, 910, 41, 38, 31, 2, 14, 52);
        Feats.Check(m);
    }
    public void TestGarden(string line) { Save.Me.bed = line.Replace('_', ' '); Garden(); }
    public string TestState() => $"{state} {Mode} plate {Plate} task {Lesson.task}/{Lesson.tasks} {Lesson.doing} {Lesson.subject} asked {Lesson.asked} slips {Lesson.mistakes} done {Done} leaves {Leaves} seeds {view.Nodes.Count()} size {cam.orthographicSize:0.0}";
#endif
}
