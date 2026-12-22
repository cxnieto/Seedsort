using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class Grove : MonoBehaviour
{
    enum State { Menu, Plates, Playing, Paused, Results }

    const int GroveLives = 3, GroveMaxNodes = 15;
    const string Prefix = "Seedsort.v2.";
    static readonly Vector3 Hover = new(0f, 1.45f, -0.5f);
    static readonly string[] Roman = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };

    public TreeView view;
    public Seed seed;
    public Camera cam;

    State state;
    int levelIndex, task, stepIndex, mistakes, lives, score, unlocked, groveBest, groveDone;
    bool grove, busy, hunting;
    float timer, timerMax, nextTaskAt = -1f, stampAt = -1f;
    SeedTree tree;
    SeedTask current;
    List<Step> path;
    SeedTree.Node cursor;
    readonly List<SeedTask> tasks = new();

    Ui ui;
    RectTransform menu, plates, hud, pause, results, labelLayer;
    Text groveLabel, volumeLabel, header, verb, value, hint, meta, seedLabel, resultTitle, resultBig, resultNote, resultRecord;
    Image timeFill, stamp;
    GameObject timeBar, nextButton;
    Image[] leaves, flowers;
    Sprite leafFull, leafLost, flowerOn, flowerOff;
    TagButton[] steps;
    Button[] cards;
    Image[] cardImages;
    Sprite cardFace, cardDown;
    GameObject againButton;
    Text herbariumLabel;
    Text[] cardDetails;
    Image[][] cardFlowers;
    MenuFocus resultFocus;

    void Awake()
    {
        Time.timeScale = 1f;
        Sfx.Init();
        unlocked = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "Unlocked", 1), 1, Chapters.All.Length);
        groveBest = PlayerPrefs.GetInt("Seedsort.GroveBest", 0);
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Ui();
        labelLayer = ui.Screen("Seed labels");
        BuildMenu();
        BuildPlates();
        BuildHud();
        BuildPause();
        BuildResults();
        view.Bind(ui, labelLayer);
        ShowMenu();
        Sfx.Music(true);
    }

    static string Pod(string chapter) => chapter switch
    {
        Chapters.PlantChapter => "pod_sage",
        Chapters.FindChapter => "pod_indigo",
        Chapters.ClimbChapter => "pod_ochre",
        _ => "pod_rose"
    };

    static MenuFocus Focus(RectTransform screen, Selectable first)
    {
        screen.gameObject.SetActive(false);
        var focus = screen.gameObject.AddComponent<MenuFocus>();
        focus.first = first.gameObject;
        return focus;
    }

    void BuildMenu()
    {
        menu = ui.Screen("Menu");
        var logo = Ui.Sprite("logo");
        ui.Picture(menu, logo, Ui.TopLeft, new Vector2(110f, 110f), new Vector2(780f, 780f * logo.rect.height / logo.rect.width)).gameObject.AddComponent<Sway>();
        ui.Label(menu, "a herbarium of ordered roots", 44, Ui.TopLeft, new Vector2(140f, 360f), new Vector2(800f, 60f), Ui.Sepia, Ui.Face.Italic, TextAnchor.MiddleLeft);
        var open = ui.Tag(menu, "HERBARIUM", Ui.TopLeft, new Vector2(130f, 450f), "manila", ShowPlates);
        ui.Tag(menu, "GROVE", Ui.TopLeft, new Vector2(130f, 570f), "sage", StartGrove);
        groveLabel = ui.Label(menu, "", 30, Ui.TopLeft, new Vector2(580f, 570f), new Vector2(360f, 100f), Ui.Sepia, Ui.Face.Italic, TextAnchor.MiddleLeft);
        volumeLabel = ui.Tag(menu, "VOLUME", Ui.TopLeft, new Vector2(130f, 690f), "paper", CycleVolume).label;
        ui.Tag(menu, "QUIT", Ui.TopLeft, new Vector2(130f, 810f), "paper", Quit);
        ui.Label(menu, "smaller goes left  ·  bigger goes right", 26, Ui.TopLeft, new Vector2(140f, 950f), new Vector2(900f, 40f), Ui.Sepia, Ui.Face.Typed, TextAnchor.MiddleLeft);
        Focus(menu, open);
    }

    void BuildPlates()
    {
        plates = ui.Screen("Plates");
        ui.Cover(plates, Ui.Fade(Ui.Paper, 0.9f));
        ui.Label(plates, "The Herbarium", 96, Ui.Top, new Vector2(0f, 50f), new Vector2(1600f, 120f), Ui.Ink);
        ui.Label(plates, "Plant  ·  Find  ·  Climb  ·  Prune", 34, Ui.Top, new Vector2(0f, 160f), new Vector2(1600f, 50f), Ui.Sepia, Ui.Face.Italic);
        int count = Chapters.All.Length;
        cards = new Button[count];
        cardImages = new Image[count];
        cardFace = Ui.Sprite("card", 44f);
        cardDown = Ui.Sprite("card_down", 44f);
        cardDetails = new Text[count];
        cardFlowers = new Image[count][];
        flowerOn = Ui.Sprite("flower_on");
        flowerOff = Ui.Sprite("flower_off");
        for (int i = 0; i < count; i++)
        {
            int index = i, row = i / 6, col = i % 6, inRow = row == 0 ? 6 : count - 6;
            float x = (col - (inRow - 1) / 2f) * 290f;
            var level = Chapters.All[i];
            var card = ui.Card(plates, Ui.Top, new Vector2(x, 240f + row * 370f), new Vector2(260f, 340f));
            card.pivot = Ui.Top;
            card.localRotation = Quaternion.Euler(0f, 0f, (i * 37 % 5 - 2) * 0.6f);
            var button = card.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock { normalColor = Color.white, highlightedColor = new Color(1f, 0.98f, 0.93f), selectedColor = new Color(1f, 0.95f, 0.86f), pressedColor = new Color(0.92f, 0.88f, 0.8f), disabledColor = Color.white, colorMultiplier = 1f, fadeDuration = 0.08f };
            button.onClick.AddListener(Sfx.Click);
            button.onClick.AddListener(() => StartLevel(index));
            cards[i] = button;
            cardImages[i] = card.GetComponent<Image>();
            ui.Label(card, "Pl. " + Roman[i], 26, Ui.TopLeft, new Vector2(22f, 16f), new Vector2(200f, 36f), Ui.Sepia, Ui.Face.Italic, TextAnchor.MiddleLeft);
            ui.Picture(card, Ui.Sprite(Pod(level.Chapter)), Ui.Top, new Vector2(0f, 56f), new Vector2(118f, 118f));
            ui.Label(card, level.Name, level.Name.Length > 12 ? 28 : 34, Ui.Top, new Vector2(0f, 180f), new Vector2(236f, 80f), Ui.Ink);
            cardDetails[i] = ui.Label(card, "", 18, Ui.Top, new Vector2(0f, 252f), new Vector2(236f, 26f), Ui.Sepia, Ui.Face.Typed);
            cardFlowers[i] = new Image[3];
            for (int f = 0; f < 3; f++) cardFlowers[i][f] = ui.Picture(card, flowerOff, Ui.Top, new Vector2((f - 1) * 54f, 280f), new Vector2(50f, 50f));
        }
        var back = ui.Tag(plates, "BACK", new Vector2(1f, 0f), new Vector2(-60f, -30f), "paper", ShowMenu, 0.75f);
        Focus(plates, cards[0]);
        back.navigation = new Navigation { mode = Navigation.Mode.Automatic };
    }

    void BuildHud()
    {
        hud = ui.Screen("Hud");
        var label = ui.Card(hud, Ui.TopRight, new Vector2(-40f, 30f), new Vector2(620f, 330f), "label");
        label.localRotation = Quaternion.Euler(0f, 0f, 1.2f);
        header = ui.Label(label, "", 20, Ui.TopLeft, new Vector2(42f, 34f), new Vector2(536f, 30f), Ui.Sepia, Ui.Face.Typed, TextAnchor.MiddleLeft);
        ui.Picture(label, null, Ui.TopLeft, new Vector2(42f, 70f), new Vector2(536f, 3f), Ui.Fade(Ui.Sepia, 0.7f));
        verb = ui.Label(label, "", 40, Ui.TopLeft, new Vector2(42f, 82f), new Vector2(330f, 60f), Ui.Ink, Ui.Face.Typed, TextAnchor.MiddleLeft);
        value = ui.Label(label, "", 130, Ui.TopRight, new Vector2(-66f, 50f), new Vector2(260f, 140f), Ui.Indigo, Ui.Face.Hand, TextAnchor.MiddleRight);
        hint = ui.Label(label, "", 23, Ui.TopLeft, new Vector2(42f, 172f), new Vector2(536f, 70f), Ui.Ink, Ui.Face.Typed, TextAnchor.UpperLeft);
        ui.Picture(label, null, Ui.TopLeft, new Vector2(42f, 250f), new Vector2(536f, 3f), Ui.Fade(Ui.Sepia, 0.7f));
        meta = ui.Label(label, "", 22, Ui.TopLeft, new Vector2(42f, 260f), new Vector2(536f, 34f), Ui.Sepia, Ui.Face.Typed, TextAnchor.MiddleLeft);

        leafFull = Ui.Sprite("leaf_full");
        leafLost = Ui.Sprite("leaf_lost");
        leaves = new Image[GroveLives];
        for (int i = 0; i < GroveLives; i++) leaves[i] = ui.Picture(hud, leafFull, Ui.TopLeft, new Vector2(70f + i * 96f, 50f), new Vector2(90f, 120f));
        var back = ui.Picture(hud, null, Ui.TopLeft, new Vector2(74f, 200f), new Vector2(280f, 12f), Ui.PaperDark);
        timeBar = back.gameObject;
        timeFill = ui.Picture(back.transform, null, Ui.TopLeft, Vector2.zero, back.rectTransform.sizeDelta, Ui.Moss);
        timeFill.sprite = Ui.Sprite("white");
        timeFill.type = Image.Type.Filled;
        timeFill.fillMethod = Image.FillMethod.Horizontal;

        steps = new[]
        {
            ui.Tag(hud, "‹ A  SMALLER", Ui.Bottom, new Vector2(-370f, -36f), "paper", () => Press(Step.Left), 0.82f),
            ui.Tag(hud, "S  HERE", Ui.Bottom, new Vector2(0f, -36f), "manila", () => Press(Step.Here), 0.82f),
            ui.Tag(hud, "BIGGER  D ›", Ui.Bottom, new Vector2(370f, -36f), "paper", () => Press(Step.Right), 0.82f)
        };
        foreach (var s in steps)
        {
            s.navigation = new Navigation { mode = Navigation.Mode.None };
            s.hoverSelect = false;
            s.onClick.RemoveListener(Sfx.Click);
        }
        seedLabel = ui.Label(hud, "", 58, Ui.BottomLeft, Vector2.zero, new Vector2(160f, 90f), Ui.Ink, Ui.Face.Hand);
        seedLabel.rectTransform.pivot = Ui.Middle;
        hud.gameObject.SetActive(false);
    }

    void BuildPause()
    {
        pause = ui.Screen("Pause");
        ui.Cover(pause, Ui.Fade(Ui.Ink, 0.55f));
        var card = ui.Card(pause, Ui.Middle, Vector2.zero, new Vector2(620f, 660f));
        ui.Label(card, "Pressed for later", 58, Ui.Top, new Vector2(0f, 50f), new Vector2(560f, 80f), Ui.Ink);
        var resume = ui.Tag(card, "RESUME", Ui.Top, new Vector2(0f, 170f), "manila", Resume);
        ui.Tag(card, "RESTART", Ui.Top, new Vector2(0f, 300f), "sage", Restart);
        ui.Tag(card, "HERBARIUM", Ui.Top, new Vector2(0f, 430f), "paper", ShowPlates);
        ui.Label(card, "Esc to resume", 24, Ui.Top, new Vector2(0f, 570f), new Vector2(560f, 40f), Ui.Sepia, Ui.Face.Typed);
        Focus(pause, resume);
    }

    void BuildResults()
    {
        results = ui.Screen("Results");
        var card = ui.Card(results, Ui.Middle, new Vector2(400f, 0f), new Vector2(820f, 880f));
        card.localRotation = Quaternion.Euler(0f, 0f, -0.8f);
        resultTitle = ui.Label(card, "", 58, Ui.Top, new Vector2(0f, 60f), new Vector2(740f, 150f), Ui.Ink);
        resultBig = ui.Label(card, "", 150, Ui.Top, new Vector2(0f, 210f), new Vector2(740f, 170f), Ui.Indigo, Ui.Face.Hand);
        flowers = new Image[3];
        for (int i = 0; i < 3; i++) flowers[i] = ui.Picture(card, flowerOn, Ui.Top, new Vector2((i - 1) * 130f, 230f), new Vector2(120f, 120f));
        stamp = ui.Picture(card, Ui.Sprite("stamp"), Ui.Top, new Vector2(150f, 380f), new Vector2(400f, 162f));
        resultNote = ui.Label(card, "", 26, Ui.Top, new Vector2(0f, 570f), new Vector2(720f, 70f), Ui.Sepia, Ui.Face.Typed);
        resultRecord = ui.Label(card, "", 32, Ui.Top, new Vector2(0f, 640f), new Vector2(720f, 50f), Ui.Ink, Ui.Face.Italic);
        nextButton = ui.Tag(card, "NEXT", Ui.Top, new Vector2(-265f, 730f), "manila", NextLevel, 0.6f).gameObject;
        var again = ui.Tag(card, "AGAIN", Ui.Top, new Vector2(0f, 730f), "sage", Restart, 0.6f);
        herbariumLabel = ui.Tag(card, "HERBARIUM", Ui.Top, new Vector2(265f, 730f), "paper", () => { if (grove) ShowMenu(); else ShowPlates(); }, 0.6f).label;
        againButton = again.gameObject;
        resultFocus = Focus(results, again);
    }

    void Show(RectTransform screen)
    {
        foreach (var s in new[] { menu, plates, hud, pause, results })
            s.gameObject.SetActive(s == screen || s == hud && screen == pause);
        bool playing = screen == hud || screen == pause;
        seed.gameObject.SetActive(playing);
        labelLayer.gameObject.SetActive(screen != plates);
    }

    void ShowMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        grove = false;
        tree = SeedTree.From(new[] { 50, 25, 75, 12, 37, 62, 88, 30, 70 });
        view.Clear();
        view.Sync(tree);
        groveLabel.text = groveBest > 0 ? $"best {groveBest} seeds" : "how long can your roots last?";
        RefreshVolume();
        Show(menu);
    }

    void ShowPlates()
    {
        Time.timeScale = 1f;
        if (state is not (State.Menu or State.Plates)) ShowMenu();
        state = State.Plates;
        for (int i = 0; i < cards.Length; i++)
        {
            bool open = i < unlocked;
            int best = PlayerPrefs.GetInt($"{Prefix}Stars{i}", -1);
            cards[i].interactable = open;
            cardImages[i].sprite = open ? cardFace : cardDown;
            for (int c = 1; c <= 2; c++) cards[i].transform.GetChild(c).gameObject.SetActive(open);
            cardDetails[i].text = open ? $"{Chapters.All[i].Chapter}  ·  {Chapters.All[i].Tasks.Length} tasks" : "face down";
            for (int f = 0; f < 3; f++)
            {
                cardFlowers[i][f].gameObject.SetActive(open);
                cardFlowers[i][f].sprite = f < best ? flowerOn : flowerOff;
            }
        }
        Show(plates);
    }

    void RefreshVolume() => volumeLabel.text = $"VOLUME {Mathf.RoundToInt(Sfx.Volume * 100f)}%";

    void CycleVolume()
    {
        float next = Sfx.Volume + 0.2f;
        Sfx.Volume = next > 1.01f ? 0f : next;
        RefreshVolume();
    }

    void StartLevel(int index)
    {
        grove = false;
        levelIndex = index;
        var level = Chapters.All[index];
        tree = SeedTree.From(level.Start);
        tasks.Clear();
        tasks.AddRange(level.Tasks);
        header.text = $"PL. {Roman[index]}  ·  {level.Name.ToUpperInvariant()}";
        Begin();
    }

    void StartGrove()
    {
        grove = true;
        tree = SeedTree.From(new[] { 50 });
        tasks.Clear();
        groveDone = 0;
        lives = GroveLives;
        header.text = "ENDLESS GROVE";
        Begin();
    }

    void Restart()
    {
        if (grove) StartGrove();
        else StartLevel(levelIndex);
    }

    void NextLevel() => StartLevel(Mathf.Min(levelIndex + 1, Chapters.All.Length - 1));

    void Begin()
    {
        Time.timeScale = 1f;
        CancelInvoke();
        view.Clear();
        view.Sync(tree);
        task = mistakes = score = 0;
        state = State.Playing;
        Show(hud);
        timeBar.SetActive(grove);
        foreach (var l in leaves) l.gameObject.SetActive(grove);
        BeginTask();
    }

    void BeginTask()
    {
        current = grove ? Chapters.RandomTask(tree, () => Random.value, GroveMaxNodes) : tasks[task];
        path = Chapters.Path(tree, current);
        stepIndex = 0;
        cursor = tree.Root;
        busy = hunting = false;
        seed.Snap(view.transform.position + Vector3.up * 2.6f + Hover);
        seed.target = view.Position(cursor) + Hover;
        verb.text = Chapters.Verb(current.Kind);
        value.text = current.HasValue ? current.Value.ToString() : "?";
        hint.text = Chapters.Hint(current.Kind);
        hint.color = Ui.Ink;
        timerMax = timer = grove ? Chapters.GroveTime(groveDone) : 0f;
        RefreshProgress();
        UpdateSlots();
        Sfx.Drop();
        if (tree.Root == null && current.Kind == TaskKind.Plant)
        {
            busy = true;
            Invoke(nameof(PlantRoot), 0.5f);
        }
    }

    void UpdateSlots() => view.ShowSlots(cursor, !busy && current.Kind is TaskKind.Plant or TaskKind.Seek);

    void PlantRoot()
    {
        tree.Insert(current.Value);
        view.Sync(tree);
        Fx.Leaves(view.transform.position, 16);
        Succeed("the first root");
    }

    void RefreshProgress()
    {
        meta.text = grove ? $"{groveDone} seeds        {score} points" : $"task {Mathf.Min(task + 1, tasks.Count)} of {tasks.Count}        misses {mistakes}";
        for (int i = 0; i < leaves.Length; i++) leaves[i].sprite = i < lives ? leafFull : leafLost;
    }

    void Press(Step input)
    {
        if (busy || state != State.Playing || stepIndex >= path.Count) return;
        steps[(int)input == 2 ? 1 : (int)input == 0 ? 0 : 2].Flash();
        Step expected = path[stepIndex];
        if (input != expected)
        {
            Mistake();
            return;
        }
        Sfx.Step(stepIndex);
        if (input == Step.Here)
        {
            if (current.Kind == TaskKind.Prune)
            {
                var target = tree.Find(current.Value);
                bool twoBranches = target.Left != null && target.Right != null;
                string note = twoBranches ? $"{cursor.Value} took its place" : $"cut {current.Value}";
                tree.Delete(current.Value);
                view.Sync(tree);
                Fx.Leaves(seed.transform.position, 24);
                Succeed(note);
                return;
            }
            view.View(cursor)?.Pulse();
            Succeed(current.Kind switch
            {
                TaskKind.Least => $"{cursor.Value} is the smallest",
                TaskKind.Most => $"{cursor.Value} is the biggest",
                TaskKind.Next => $"{cursor.Value} comes right after {current.Value}",
                _ => $"found {current.Value}"
            });
            return;
        }
        var next = input == Step.Left ? cursor.Left : cursor.Right;
        if (next == null)
        {
            seed.target = view.SlotPosition(cursor, input == Step.Left) + Hover;
            if (current.Kind == TaskKind.Plant)
            {
                var parent = cursor;
                tree.Insert(current.Value);
                view.Sync(tree);
                Fx.Leaves(view.SlotPosition(parent, input == Step.Left), 18);
                Succeed($"{current.Value} took root");
            }
            else Succeed($"{current.Value} isn't in the tree");
            return;
        }
        if (current.Kind is TaskKind.Prune or TaskKind.Next && cursor.Value == current.Value) hunting = true;
        cursor = next;
        stepIndex++;
        seed.target = view.Position(cursor) + Hover;
        UpdateSlots();
    }

    string Correction()
    {
        int here = cursor != null ? cursor.Value : 0;
        Step want = path[stepIndex];
        if (current.Kind == TaskKind.Next && cursor != null && tree.Find(current.Value) is { Right: null } && current.Value != here)
            return $"{current.Value} has no right branch: the next one is where you last turned left";
        return want switch
        {
            Step.Here when hunting => "this is the smallest value on that side: here",
            Step.Here when current.Kind == TaskKind.Least => "nothing smaller below: this is it",
            Step.Here when current.Kind == TaskKind.Most => "nothing bigger below: this is it",
            Step.Here when current.Kind == TaskKind.Next => $"{here} is the next one after {current.Value}",
            Step.Here => $"{current.Value} is right here",
            Step.Right when current.Kind is TaskKind.Prune or TaskKind.Next && here == current.Value => "go right once, then all the way left",
            Step.Left when hunting => "keep going left to the smallest value",
            Step.Left when current.Kind == TaskKind.Least => "the smallest is always further left",
            Step.Right when current.Kind == TaskKind.Most => "the biggest is always further right",
            Step.Left => $"{current.Value} is smaller than {here}: go left",
            _ => $"{current.Value} is bigger than {here}: go right"
        };
    }

    void Mistake()
    {
        mistakes++;
        seed.Shake();
        view.View(cursor)?.Shake();
        Fx.Ink(seed.transform.position, 6);
        Sfx.Wrong();
        hint.text = Correction();
        hint.color = Ui.Stamp;
        if (grove) Lose();
        else RefreshProgress();
    }

    void Lose()
    {
        lives--;
        RefreshProgress();
        if (lives <= 0) Finish();
    }

    void Succeed(string note)
    {
        busy = true;
        UpdateSlots();
        hint.text = note;
        hint.color = Ui.Moss;
        score += grove ? 100 + Mathf.RoundToInt(timer / Mathf.Max(0.1f, timerMax) * 100f) : 100;
        Sfx.Grow();
        if (grove) groveDone++;
        else task++;
        RefreshProgress();
        nextTaskAt = Time.time + 0.95f;
    }

    void Finish()
    {
        state = State.Results;
        busy = true;
        CancelInvoke();
        view.ShowSlots(null, false);
        bool record = false;
        if (grove)
        {
            record = groveDone > groveBest;
            if (record)
            {
                groveBest = groveDone;
                PlayerPrefs.SetInt("Seedsort.GroveBest", groveBest);
            }
            resultTitle.text = "The Grove Rests";
            resultBig.text = groveDone.ToString();
            resultNote.text = $"seeds sorted   ·   {score} points";
            resultRecord.text = record ? "a new best" : groveBest > 0 ? $"best so far: {groveBest}" : "";
            foreach (var f in flowers) f.gameObject.SetActive(false);
            nextButton.SetActive(false);
            Sfx.Lose();
        }
        else
        {
            int stars = Chapters.Stars(mistakes);
            int previous = PlayerPrefs.GetInt($"{Prefix}Stars{levelIndex}", -1);
            record = stars > previous;
            if (record) PlayerPrefs.SetInt($"{Prefix}Stars{levelIndex}", stars);
            if (levelIndex + 2 > unlocked && levelIndex + 1 < Chapters.All.Length)
            {
                unlocked = levelIndex + 2;
                PlayerPrefs.SetInt(Prefix + "Unlocked", unlocked);
            }
            resultTitle.text = $"Pl. {Roman[levelIndex]}\n{Chapters.All[levelIndex].Name}";
            resultBig.text = "";
            for (int i = 0; i < 3; i++)
            {
                flowers[i].gameObject.SetActive(true);
                flowers[i].sprite = i < stars ? flowerOn : flowerOff;
            }
            int height = tree.Height(), best = SeedTree.BestHeight(tree.Count);
            string misses = mistakes == 0 ? "no misses" : mistakes == 1 ? "1 miss" : $"{mistakes} misses";
            resultNote.text = $"{misses}   ·   height {height}" + (height == best ? "\nas balanced as it gets" : $"\nbalanced would be {best}");
            resultRecord.text = levelIndex + 1 < Chapters.All.Length && levelIndex + 1 == unlocked - 1 && previous < 0 ? $"Pl. {Roman[levelIndex + 1]} is no longer face down" : "";
            nextButton.SetActive(levelIndex + 1 < Chapters.All.Length);
            Sfx.Win();
        }
        PlayerPrefs.Save();
        stamp.gameObject.SetActive(false);
        stampAt = grove ? -1f : Time.unscaledTime + 0.6f;
        herbariumLabel.text = grove ? "MENU" : "HERBARIUM";
        resultFocus.first = nextButton.activeSelf ? nextButton : againButton;
        Show(results);
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = State.Playing;
        Show(hud);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Update()
    {
        var k = Keyboard.current;
        var pad = Gamepad.current;
        bool back = k != null && k.escapeKey.wasPressedThisFrame || pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame && state == State.Plates);
#if UNITY_EDITOR
        if (state is State.Menu or State.Plates && k != null && k.f6Key.wasPressedThisFrame)
        {
            unlocked = Chapters.All.Length;
            if (state == State.Plates) ShowPlates();
        }
        if (state == State.Playing && k != null && k.f7Key.wasPressedThisFrame && !busy && stepIndex < path.Count) Press(path[stepIndex]);
#endif
        switch (state)
        {
            case State.Plates when back:
                ShowMenu();
                break;
            case State.Playing:
                Play(k, pad);
                if (state == State.Playing && back)
                {
                    state = State.Paused;
                    Time.timeScale = 0f;
                    Show(pause);
                }
                break;
            case State.Paused when back:
                Resume();
                break;
            case State.Results when stampAt > 0f && Time.unscaledTime >= stampAt:
                stampAt = -1f;
                stamp.gameObject.SetActive(true);
                stamp.rectTransform.localScale = Vector3.one * 1.6f;
                Sfx.Thump();
                break;
        }
        var s = stamp.rectTransform;
        s.localScale = Vector3.Lerp(s.localScale, Vector3.one, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 18f));
        s.localRotation = Quaternion.Euler(0f, 0f, -8f);
        timeFill.fillAmount = Mathf.Clamp01(timerMax > 0f ? timer / timerMax : 0f);
        timeFill.color = timeFill.fillAmount < 0.3f ? Ui.Stamp : Ui.Moss;
        seedLabel.text = state is State.Playing or State.Paused && current.HasValue ? current.Value.ToString() : state is State.Playing or State.Paused ? "?" : "";
        Vector3 v = cam.WorldToViewportPoint(seed.visual.position);
        seedLabel.rectTransform.anchoredPosition = new Vector2(v.x * ui.Root.rect.width, v.y * ui.Root.rect.height - 6f);
        FrameCamera();
    }

    void Play(Keyboard k, Gamepad pad)
    {
        if (k != null)
        {
            if (k.aKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame) Press(Step.Left);
            if (k.dKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame) Press(Step.Right);
            if (k.sKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Press(Step.Here);
        }
        if (pad != null)
        {
            if (pad.dpad.left.wasPressedThisFrame || pad.leftStick.left.wasPressedThisFrame) Press(Step.Left);
            if (pad.dpad.right.wasPressedThisFrame || pad.leftStick.right.wasPressedThisFrame) Press(Step.Right);
            if (pad.buttonSouth.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) Press(Step.Here);
        }
        if (grove && !busy)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                Sfx.Wrong();
                Lose();
                if (state == State.Playing)
                {
                    BeginTask();
                    hint.text = "too slow, the seed withered";
                    hint.color = Ui.Stamp;
                }
            }
        }
        if (state == State.Playing && busy && nextTaskAt > 0f && Time.time >= nextTaskAt)
        {
            nextTaskAt = -1f;
            if (!grove && task >= tasks.Count) Finish();
            else BeginTask();
        }
    }

    void FrameCamera()
    {
        var b = view.Extent();
        b.Encapsulate(view.transform.position + Vector3.up * 2.4f);
        float shift = state switch { State.Menu or State.Plates => -0.24f, State.Results => 0.27f, _ => 0.1f };
        float aspect = cam.aspect, top = state is State.Playing or State.Paused ? 1.2f : 0.6f;
        float halfWidth = (b.extents.x + 1.6f) / (1f - 2f * Mathf.Abs(shift));
        float size = Mathf.Max(b.extents.y + 1.8f + top, halfWidth / aspect, 5f);
        Vector3 center = new(b.center.x + shift * 2f * size * aspect, b.center.y + top * 0.4f, cam.transform.position.z);
        float t = 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, t);
        cam.transform.position = Vector3.Lerp(cam.transform.position, center, t);
    }
}
