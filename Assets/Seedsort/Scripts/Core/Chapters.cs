using System.Collections.Generic;

public enum TaskKind { Plant, Seek, Prune, Least, Most, Next }

public struct SeedTask
{
    public TaskKind Kind;
    public int Value;

    public SeedTask(TaskKind kind, int value)
    {
        Kind = kind;
        Value = value;
    }

    public bool HasValue => Kind is not (TaskKind.Least or TaskKind.Most);
}

public class Level
{
    public string Name, Chapter;
    public int[] Start;
    public SeedTask[] Tasks;
}

public static class Chapters
{
    public const string PlantChapter = "PLANT", FindChapter = "FIND", ClimbChapter = "CLIMB", PruneChapter = "PRUNE", MixedChapter = "ALL";

    static SeedTask P(int v) => new(TaskKind.Plant, v);
    static SeedTask S(int v) => new(TaskKind.Seek, v);
    static SeedTask X(int v) => new(TaskKind.Prune, v);
    static SeedTask N(int v) => new(TaskKind.Next, v);
    static readonly SeedTask Low = new(TaskKind.Least, 0), High = new(TaskKind.Most, 0);

    public static readonly Level[] All =
    {
        new() { Name = "First Sprout", Chapter = PlantChapter, Start = new int[0], Tasks = new[] { P(50), P(30), P(70), P(20), P(40), P(60), P(80) } },
        new() { Name = "Crooked Branch", Chapter = PlantChapter, Start = new int[0], Tasks = new[] { P(15), P(8), P(23), P(4), P(12), P(19), P(27), P(2), P(6) } },
        new() { Name = "Long Climb", Chapter = PlantChapter, Start = new int[0], Tasks = new[] { P(10), P(20), P(30), P(40), P(35), P(25), P(15), P(5) } },
        new() { Name = "Wild Grove", Chapter = PlantChapter, Start = new int[0], Tasks = new[] { P(42), P(17), P(65), P(9), P(31), P(50), P(88), P(25), P(36), P(58), P(72) } },
        new() { Name = "Lost Seeds", Chapter = FindChapter, Start = new[] { 50, 30, 70, 20, 40, 60, 80 }, Tasks = new[] { S(60), S(20), S(45), S(80), S(10) } },
        new() { Name = "Deep Roots", Chapter = FindChapter, Start = new[] { 42, 17, 65, 9, 31, 50, 88, 25, 36, 58, 72 }, Tasks = new[] { S(36), S(58), S(26), S(9), S(90), S(72) } },
        new() { Name = "Low and High", Chapter = ClimbChapter, Start = new[] { 50, 30, 70, 20, 40, 60, 80, 35, 90 }, Tasks = new[] { Low, High, P(10), Low, P(95), High } },
        new() { Name = "Next of Kin", Chapter = ClimbChapter, Start = new[] { 50, 30, 70, 20, 40, 60, 80, 35, 45, 65 }, Tasks = new[] { N(30), N(45), N(60), N(20), N(70), N(40) } },
        new() { Name = "First Prune", Chapter = PruneChapter, Start = new[] { 50, 30, 70, 20, 40, 60, 80 }, Tasks = new[] { X(20), X(30), X(70) } },
        new() { Name = "Heartwood", Chapter = PruneChapter, Start = new[] { 50, 30, 70, 20, 40, 60, 80, 65, 75 }, Tasks = new[] { X(50), X(60), X(40) } },
        new() { Name = "Old Oak", Chapter = MixedChapter, Start = new[] { 44, 22, 66, 11, 33, 55, 77, 28, 38, 60, 70, 90 }, Tasks = new[] { P(35), S(60), N(38), X(22), P(62), Low, X(66), S(28), X(44) } },
    };

    public static int Stars(int mistakes) => mistakes <= 0 ? 3 : mistakes == 1 ? 2 : mistakes == 2 ? 1 : 0;

    public static string Verb(TaskKind kind) => kind switch
    {
        TaskKind.Plant => "PLANT",
        TaskKind.Seek => "FIND",
        TaskKind.Prune => "PRUNE",
        TaskKind.Least => "SMALLEST",
        TaskKind.Most => "BIGGEST",
        _ => "NEXT AFTER"
    };

    public static string Hint(TaskKind kind) => kind switch
    {
        TaskKind.Plant => "find the empty spot where it belongs",
        TaskKind.Seek => "find it, or the empty spot that proves it's not here",
        TaskKind.Prune => "cut it out. Two branches? take its successor",
        TaskKind.Least => "find the smallest seed in the tree",
        TaskKind.Most => "find the biggest seed in the tree",
        _ => "find the smallest seed that is bigger"
    };

    public static List<Step> Path(SeedTree tree, SeedTask task) => task.Kind switch
    {
        TaskKind.Plant => tree.PathToInsert(task.Value),
        TaskKind.Seek => tree.PathToFind(task.Value),
        TaskKind.Prune => tree.PathToDelete(task.Value),
        TaskKind.Least => tree.Min() is { } low ? tree.PathToFind(low.Value) : new List<Step>(),
        TaskKind.Most => tree.Max() is { } high ? tree.PathToFind(high.Value) : new List<Step>(),
        _ => tree.PathToNext(task.Value)
    };

    public static int Answer(SeedTree tree, SeedTask task) => task.Kind switch
    {
        TaskKind.Least => tree.Min()?.Value ?? 0,
        TaskKind.Most => tree.Max()?.Value ?? 0,
        TaskKind.Next => tree.Next(task.Value)?.Value ?? 0,
        _ => task.Value
    };

    public static SeedTask RandomTask(SeedTree tree, System.Func<float> random, int maxNodes)
    {
        var values = tree.InOrder();
        int Pick() => values[(int)(random() * values.Count) % values.Count];
        float r = random();
        if (values.Count >= maxNodes || values.Count >= 6 && r < 0.2f) return new SeedTask(TaskKind.Prune, Pick());
        if (values.Count >= 5 && r < 0.3f) return random() < 0.5f ? Low : High;
        if (values.Count >= 5 && r < 0.4f)
        {
            int v = values[(int)(random() * (values.Count - 1)) % (values.Count - 1)];
            return N(v);
        }
        if (values.Count >= 4 && r < 0.6f) return new SeedTask(TaskKind.Seek, random() < 0.6f ? Pick() : 1 + (int)(random() * 98f));
        int pick;
        do pick = 1 + (int)(random() * 98f); while (tree.Contains(pick));
        return P(pick);
    }

    public static float GroveTime(int seedsDone) => System.Math.Max(3.5f, 9f - seedsDone * 0.25f);
}
