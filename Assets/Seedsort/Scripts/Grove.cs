using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class Grove : MonoBehaviour
{
    enum State { Menu, Playing, Paused, Results }

    public TreeView view;
    public Seed seed;
    public Camera cam;

    const int GroveLives = 3, GroveMaxNodes = 15;

    State state;
    int levelIndex, task, stepIndex, mistakes, lives, score, unlocked, groveBest, groveDone;
    bool grove, busy, hunting;
    float timer, timerMax, nextTaskAt = -1f;
    SeedTree tree;
    SeedTask current;
    List<Step> path;
    SeedTree.Node cursor;
    readonly List<SeedTask> tasks = new();

    Ui ui;
    RectTransform menu, hud, pause, results, labelLayer;
    Text titleLabel, promptLabel, hintLabel, progressLabel, seedLabel, volumeLabel, groveLabel, resultTitle, resultLine, resultScore;
    Image timerBar;
    GameObject timerBack, nextButton;
    Image[] stars;
    Text[] levelLabels;
    Button[] levelButtons;

    void Awake()
    {
        Time.timeScale = 1f;
        Sfx.Init();
        unlocked = Mathf.Clamp(PlayerPrefs.GetInt("Seedsort.Unlocked", 1), 1, Chapters.All.Length);
        groveBest = PlayerPrefs.GetInt("Seedsort.GroveBest", 0);
        BuildUi();
        view.Bind(ui, labelLayer);
        ShowMenu();
    }

    void BuildUi()
    {
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Ui("UI", 10);
        var dimColor = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.86f);
        var grey = new Color(0.4f, 0.36f, 0.32f);
        labelLayer = ui.Group(ui.Root);

        menu = ui.Group(ui.Root);
        var logoTex = Resources.Load<Texture2D>("UI/logo");
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
        Ui.Place(logo, menu, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(760f, 760f * logoTex.height / logoTex.width));
        logo.GetComponent<RawImage>().texture = logoTex;
        logo.GetComponent<RawImage>().raycastTarget = false;
        logo.AddComponent<Bob>();
        var card = ui.Panel(menu, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1120f, 600f), dimColor);
        levelLabels = new Text[Chapters.All.Length];
        levelButtons = new Button[Chapters.All.Length];
        string[] chapters = { "PLANT", "FIND", "PRUNE" };
        for (int c = 0; c < 3; c++)
            ui.Label(card, chapters[c], 30, new Vector2(0.5f, 1f), new Vector2((c - 1) * 350f, -30f), Ui.Sun, true);
        for (int i = 0; i < Chapters.All.Length; i++)
        {
            int index = i;
            int col = i < 4 ? 0 : i < 6 ? 1 : 2, row = i < 4 ? i : i < 6 ? i - 4 : i - 6;
            var b = ui.MakeButton(card, "", new Vector2(0.5f, 1f), new Vector2((col - 1) * 350f, -100f - row * 80f), Ui.Teal, () => StartLevel(index), 320f);
            b.GetComponent<RectTransform>().sizeDelta = new Vector2(320f, 68f);
            levelButtons[i] = b;
            levelLabels[i] = b.GetComponentInChildren<Text>();
            levelLabels[i].fontSize = 26;
        }
        var groveButton = ui.MakeButton(card, "ENDLESS GROVE", new Vector2(0.5f, 0f), new Vector2(-230f, 110f), Ui.Coral, StartGrove, 420f);
        groveLabel = ui.Label(card, "", 26, new Vector2(0.5f, 0f), new Vector2(-230f, 70f), Ui.Sun, true);
        volumeLabel = ui.MakeButton(card, "", new Vector2(0.5f, 0f), new Vector2(150f, 110f), grey, CycleVolume, 300f).GetComponentInChildren<Text>();
        ui.MakeButton(card, "QUIT", new Vector2(0.5f, 0f), new Vector2(410f, 110f), grey, Quit, 180f);
        ui.Label(card, "smaller goes left, bigger goes right     A / D or arrows to steer, S or SPACE for here     gamepad: stick + A", 22,
            new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Color(1f, 1f, 1f, 0.75f));
        menu.gameObject.AddComponent<MenuFocus>().first = levelButtons[0].gameObject;

        hud = ui.Group(ui.Root);
        var top = ui.Panel(hud, new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(760f, 150f), dimColor);
        titleLabel = ui.Label(top, "", 26, new Vector2(0.5f, 1f), new Vector2(0f, -12f), Ui.Sun, true);
        promptLabel = ui.Label(top, "", 64, new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), Color.white, true);
        hintLabel = ui.Label(top, "", 24, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Color(1f, 1f, 1f, 0.8f));
        var side = ui.Panel(hud, new Vector2(1f, 1f), new Vector2(-30f, -20f), new Vector2(260f, 110f), dimColor);
        side.pivot = new Vector2(1f, 1f);
        progressLabel = ui.Label(side, "", 30, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), Color.white, true);
        timerBack = ui.Panel(hud, new Vector2(0.5f, 1f), new Vector2(0f, -178f), new Vector2(560f, 18f), new Color(0f, 0f, 0f, 0.5f)).gameObject;
        timerBar = ui.Panel((RectTransform)timerBack.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(560f, 18f), Ui.Sun).GetComponent<Image>();
        timerBar.rectTransform.pivot = new Vector2(0f, 0.5f);
        var keys = ui.Panel(hud, new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(860f, 64f), dimColor);
        ui.Label(keys, "<  A  SMALLER          S  HERE          BIGGER  D  >", 30, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), Color.white, true);
        seedLabel = ui.Label(hud, "", 40, Vector2.zero, Vector2.zero, new Color(0.2f, 0.12f, 0.05f), true);
        seedLabel.rectTransform.pivot = new Vector2(0.5f, 0.5f);

        pause = ui.Group(ui.Root);
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        Ui.Place(dim, pause, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f)).SetAsFirstSibling();
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        ui.Label(pause, "PAUSED", 120, new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), Color.white, true);
        var resume = ui.MakeButton(pause, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), Ui.Coral, Resume, 420f);
        ui.MakeButton(pause, "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), Ui.Teal, Restart, 420f);
        ui.MakeButton(pause, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), grey, ShowMenu, 420f);
        pause.gameObject.AddComponent<MenuFocus>().first = resume.gameObject;

        results = ui.Group(ui.Root);
        var rc = ui.Panel(results, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 600f), dimColor);
        resultTitle = ui.Label(rc, "", 70, new Vector2(0.5f, 1f), new Vector2(0f, -36f), Ui.Sun, true);
        var starTex = Resources.Load<Texture2D>("UI/star");
        var starSprite = Sprite.Create(starTex, new Rect(0, 0, starTex.width, starTex.height), new Vector2(0.5f, 0.5f));
        stars = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            var s = new GameObject("Star", typeof(RectTransform), typeof(Image));
            Ui.Place(s, rc, new Vector2(0.5f, 1f), new Vector2((i - 1) * 120f, -140f), Vector2.one * (i == 1 ? 120f : 100f));
            stars[i] = s.GetComponent<Image>();
            stars[i].sprite = starSprite;
            stars[i].raycastTarget = false;
        }
        resultScore = ui.Label(rc, "", 64, new Vector2(0.5f, 1f), new Vector2(0f, -280f), Color.white, true);
        resultLine = ui.Label(rc, "", 28, new Vector2(0.5f, 1f), new Vector2(0f, -370f), new Color(1f, 1f, 1f, 0.85f));
        nextButton = ui.MakeButton(rc, "NEXT", new Vector2(0.5f, 0f), new Vector2(-220f, 50f), Ui.Coral, NextLevel, 220f).gameObject;
        var again = ui.MakeButton(rc, "AGAIN", new Vector2(0.5f, 0f), new Vector2(10f, 50f), Ui.Teal, Restart, 220f);
        ui.MakeButton(rc, "MENU", new Vector2(0.5f, 0f), new Vector2(240f, 50f), grey, ShowMenu, 200f);
        results.gameObject.AddComponent<MenuFocus>().first = again.gameObject;
    }

    void Show(RectTransform panel)
    {
        menu.gameObject.SetActive(panel == menu);
        hud.gameObject.SetActive(panel == hud || panel == pause);
        pause.gameObject.SetActive(panel == pause);
        results.gameObject.SetActive(panel == results);
        seed.gameObject.SetActive(panel == hud || panel == pause);
    }

    void ShowMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        tree = SeedTree.From(new[] { 50, 25, 75, 12, 37, 62, 88, 30, 70 });
        view.Clear();
        view.Sync(tree);
        for (int i = 0; i < Chapters.All.Length; i++)
        {
            bool open = i < unlocked;
            int best = PlayerPrefs.GetInt($"Seedsort.Stars{i}", -1);
            string starsText = best < 0 ? "" : $"   {new string('*', best)}{new string('-', 3 - best)}";
            levelLabels[i].text = open ? $"{i + 1}. {Chapters.All[i].Name.ToUpper()}{starsText}" : $"{i + 1}. LOCKED";
            levelButtons[i].interactable = open;
        }
        groveLabel.text = groveBest > 0 ? $"BEST  {groveBest}" : "how long can your roots last?";
        RefreshVolume();
        Show(menu);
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
        titleLabel.text = $"LEVEL {index + 1}  ·  {level.Name.ToUpper()}";
        Begin();
    }

    void StartGrove()
    {
        grove = true;
        tree = SeedTree.From(new[] { 50 });
        tasks.Clear();
        groveDone = 0;
        lives = GroveLives;
        titleLabel.text = "ENDLESS GROVE";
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
        view.Clear();
        view.Sync(tree);
        task = mistakes = score = 0;
        state = State.Playing;
        Show(hud);
        timerBack.SetActive(grove);
        BeginTask();
    }

    SeedTask RandomTask()
    {
        var values = tree.InOrder();
        float r = Random.value;
        if (values.Count >= GroveMaxNodes || (values.Count >= 6 && r < 0.2f))
            return new SeedTask(TaskKind.Prune, values[Random.Range(0, values.Count)]);
        if (values.Count >= 4 && r < 0.45f)
        {
            int v = Random.value < 0.6f ? values[Random.Range(0, values.Count)] : Random.Range(1, 100);
            return new SeedTask(TaskKind.Seek, v);
        }
        int pick;
        do pick = Random.Range(1, 100); while (tree.Contains(pick));
        return new SeedTask(TaskKind.Plant, pick);
    }

    static readonly Vector3 Hover = new(0f, 0.95f, -0.6f);

    void BeginTask()
    {
        current = grove ? RandomTask() : tasks[task];
        path = Chapters.Path(tree, current);
        stepIndex = 0;
        cursor = tree.Root;
        busy = false;
        hunting = false;
        Vector3 surface = view.transform.TransformPoint(view.rootPosition + Vector3.up * 2.6f);
        seed.Snap(surface);
        seed.target = cursor != null ? view.Position(cursor) + Hover : view.SlotPosition(null, false) + Hover;
        promptLabel.text = $"{Chapters.Verb(current.Kind)} {current.Value}";
        hintLabel.text = current.Kind switch
        {
            TaskKind.Plant => "find the empty spot where it belongs",
            TaskKind.Seek => "find it, or the empty spot that proves it's not here",
            _ => "find it and cut it out (two branches? take its successor)"
        };
        timerMax = timer = grove ? Chapters.GroveTime(groveDone) : 0f;
        RefreshProgress();
        Sfx.Drop();
        if (tree.Root == null && current.Kind == TaskKind.Plant)
        {
            busy = true;
            nextTaskAt = -1f;
            Invoke(nameof(PlantRoot), 0.5f);
        }
    }

    void PlantRoot()
    {
        tree.Insert(current.Value);
        view.Sync(tree);
        Succeed("the first root!");
    }

    void RefreshProgress()
    {
        progressLabel.text = grove ? $"{groveDone} SEEDS\nLEAVES {lives}/{GroveLives}" : $"{Mathf.Min(task + 1, tasks.Count)} / {tasks.Count}\nMISSES {mistakes}";
    }

    void Press(Step input)
    {
        if (busy || state != State.Playing) return;
        if (stepIndex >= path.Count) return;
        Step expected = path[stepIndex];
        if (input != expected)
        {
            Mistake(input);
            return;
        }
        Sfx.Step(stepIndex);
        if (input == Step.Here)
        {
            if (current.Kind == TaskKind.Seek)
            {
                view.View(cursor)?.Pulse();
                Succeed($"found {current.Value}");
            }
            else
            {
                var target = tree.Find(current.Value);
                bool twoBranches = target.Left != null && target.Right != null;
                string note = twoBranches ? $"{cursor.Value} took its place" : $"cut {current.Value}";
                tree.Delete(current.Value);
                view.Sync(tree);
                Fx.Leaves(seed.transform.position, 24);
                Succeed(note);
            }
            return;
        }

        var next = input == Step.Left ? cursor.Left : cursor.Right;
        if (next == null)
        {
            if (current.Kind == TaskKind.Plant)
            {
                seed.target = view.SlotPosition(cursor, input == Step.Left) + Hover;
                var parent = cursor;
                tree.Insert(current.Value);
                view.Sync(tree);
                Fx.Leaves(view.SlotPosition(parent, input == Step.Left), 18);
                Succeed($"{current.Value} took root");
            }
            else
            {
                seed.target = view.SlotPosition(cursor, input == Step.Left) + Hover;
                Succeed($"{current.Value} isn't in the tree");
            }
            return;
        }
        if (current.Kind == TaskKind.Prune && cursor.Value == current.Value) hunting = true;
        cursor = next;
        stepIndex++;
        seed.target = view.Position(cursor) + Hover;
    }

    void Mistake(Step input)
    {
        mistakes++;
        seed.Shake();
        view.View(cursor)?.Shake();
        Sfx.Wrong();
        int here = cursor != null ? cursor.Value : 0;
        hintLabel.text = path[stepIndex] switch
        {
            Step.Here when hunting => "this is the successor, the smallest value on the right: cut here",
            Step.Here => $"{current.Value} is right here",
            Step.Right when current.Kind == TaskKind.Prune && here == current.Value => "two branches: go right once, then all the way left",
            Step.Left when hunting => "keep going left to the smallest value",
            Step.Left => $"{current.Value} is smaller than {here}: go left",
            _ => $"{current.Value} is bigger than {here}: go right"
        };
        if (grove)
        {
            lives--;
            RefreshProgress();
            if (lives <= 0) Finish();
        }
        else RefreshProgress();
    }

    void Succeed(string note)
    {
        busy = true;
        hintLabel.text = note;
        int gained = grove ? 100 + Mathf.RoundToInt(timer / Mathf.Max(0.1f, timerMax) * 100f) : 100;
        score += gained;
        Sfx.Grow();
        if (grove) groveDone++;
        else task++;
        RefreshProgress();
        nextTaskAt = Time.time + 0.9f;
    }

    void Finish()
    {
        state = State.Results;
        busy = true;
        CancelInvoke();
        if (grove)
        {
            bool record = groveDone > groveBest;
            if (record)
            {
                groveBest = groveDone;
                PlayerPrefs.SetInt("Seedsort.GroveBest", groveBest);
            }
            resultTitle.text = "THE GROVE RESTS";
            foreach (var s in stars) s.gameObject.SetActive(false);
            resultScore.text = $"{groveDone} SEEDS";
            resultLine.text = record ? $"new best   ·   {score} points" : $"best {groveBest}   ·   {score} points";
            nextButton.SetActive(false);
            Sfx.Lose();
        }
        else
        {
            int starCount = Chapters.Stars(mistakes);
            int previous = PlayerPrefs.GetInt($"Seedsort.Stars{levelIndex}", -1);
            if (starCount > previous) PlayerPrefs.SetInt($"Seedsort.Stars{levelIndex}", starCount);
            if (levelIndex + 2 > unlocked && levelIndex + 1 < Chapters.All.Length)
            {
                unlocked = levelIndex + 2;
                PlayerPrefs.SetInt("Seedsort.Unlocked", unlocked);
            }
            resultTitle.text = "LEVEL CLEARED";
            for (int i = 0; i < 3; i++)
            {
                stars[i].gameObject.SetActive(true);
                stars[i].color = i < starCount ? Ui.Sun : new Color(1f, 1f, 1f, 0.15f);
            }
            resultScore.text = Chapters.All[levelIndex].Name.ToUpper();
            resultLine.text = mistakes == 0 ? $"no misses   ·   tree height {tree.Height()}" : $"{mistakes} {(mistakes == 1 ? "miss" : "misses")}   ·   tree height {tree.Height()}";
            nextButton.SetActive(levelIndex + 1 < Chapters.All.Length);
            Sfx.Win();
        }
        PlayerPrefs.Save();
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
        bool pausePressed = (k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
#if UNITY_EDITOR
        if (state == State.Menu && k != null && k.f6Key.wasPressedThisFrame)
        {
            unlocked = Chapters.All.Length;
            ShowMenu();
        }
#endif

        if (state == State.Playing)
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
                    lives--;
                    Sfx.Wrong();
                    hintLabel.text = "too slow, the seed withered";
                    RefreshProgress();
                    if (lives <= 0) Finish();
                    else BeginTask();
                }
            }
            if (state == State.Playing && busy && nextTaskAt > 0f && Time.time >= nextTaskAt)
            {
                nextTaskAt = -1f;
                if (!grove && task >= tasks.Count) Finish();
                else BeginTask();
            }
            if (state == State.Playing && pausePressed)
            {
                state = State.Paused;
                Time.timeScale = 0f;
                Show(pause);
            }
        }
        else if (state == State.Paused && pausePressed) Resume();

        if (timerBar) timerBar.rectTransform.sizeDelta = new Vector2(560f * Mathf.Clamp01(timerMax > 0f ? timer / timerMax : 0f), 18f);
        seedLabel.text = state is State.Playing or State.Paused ? current.Value.ToString() : "";
        Vector3 screen = cam.WorldToScreenPoint(seed.visual.position + Vector3.back * 0.6f);
        seedLabel.rectTransform.anchoredPosition = new Vector2(screen.x / Screen.width * ui.Root.rect.width, screen.y / Screen.height * ui.Root.rect.height);
        FrameCamera();
    }

    void FrameCamera()
    {
        var b = view.Extent();
        b.Encapsulate(view.transform.TransformPoint(view.rootPosition + Vector3.up * 3.2f));
        float aspect = cam.aspect;
        float size = Mathf.Max(b.extents.y + 2.6f, (b.extents.x + 1.8f) / aspect, 5f);
        if (state == State.Menu) size = Mathf.Max(size, 7f);
        Vector3 center = b.center + Vector3.up * (state == State.Menu ? -size * 0.35f : size * 0.05f);
        cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, size, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f));
        Vector3 wanted = new(center.x, center.y, cam.transform.position.z);
        cam.transform.position = Vector3.Lerp(cam.transform.position, wanted, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 3f));
    }
}
