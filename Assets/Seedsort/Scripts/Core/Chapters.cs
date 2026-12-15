using System.Collections.Generic;

public enum TaskKind { Plant, Seek, Prune }

public struct SeedTask
{
    public TaskKind Kind;
    public int Value;

    public SeedTask(TaskKind kind, int value)
    {
        Kind = kind;
        Value = value;
    }
}

public class Level
{
    public string Name;
    public int[] Start;
    public SeedTask[] Tasks;
}

public static class Chapters
{
    static SeedTask P(int v) => new(TaskKind.Plant, v);
    static SeedTask S(int v) => new(TaskKind.Seek, v);
    static SeedTask X(int v) => new(TaskKind.Prune, v);

    public static readonly Level[] All =
    {
        new() { Name = "First Sprout", Start = new int[0], Tasks = new[] { P(50), P(30), P(70), P(20), P(40), P(60), P(80) } },
        new() { Name = "Crooked Branch", Start = new int[0], Tasks = new[] { P(15), P(8), P(23), P(4), P(12), P(19), P(27), P(2), P(6) } },
        new() { Name = "Long Climb", Start = new int[0], Tasks = new[] { P(10), P(20), P(30), P(40), P(35), P(25), P(15), P(5) } },
        new() { Name = "Wild Grove", Start = new int[0], Tasks = new[] { P(42), P(17), P(65), P(9), P(31), P(50), P(88), P(25), P(36), P(58), P(72) } },
        new() { Name = "Lost Seeds", Start = new[] { 50, 30, 70, 20, 40, 60, 80 }, Tasks = new[] { S(60), S(20), S(45), S(80), S(10) } },
        new() { Name = "Deep Roots", Start = new[] { 42, 17, 65, 9, 31, 50, 88, 25, 36, 58, 72 }, Tasks = new[] { S(36), S(58), S(26), S(9), S(90), S(72) } },
        new() { Name = "First Prune", Start = new[] { 50, 30, 70, 20, 40, 60, 80 }, Tasks = new[] { X(20), X(30), X(70) } },
        new() { Name = "Heartwood", Start = new[] { 50, 30, 70, 20, 40, 60, 80, 65, 75 }, Tasks = new[] { X(50), X(60), X(40) } },
        new() { Name = "Old Oak", Start = new[] { 44, 22, 66, 11, 33, 55, 77, 28, 38, 60, 70, 90 }, Tasks = new[] { P(35), S(60), X(22), P(62), X(66), S(28), X(44) } },
    };

    public static int Stars(int mistakes) => mistakes <= 0 ? 3 : mistakes == 1 ? 2 : mistakes == 2 ? 1 : 0;

    public static string Verb(TaskKind kind) => kind switch
    {
        TaskKind.Plant => "PLANT",
        TaskKind.Seek => "FIND",
        _ => "PRUNE"
    };

    public static List<Step> Path(SeedTree tree, SeedTask task) => task.Kind switch
    {
        TaskKind.Plant => tree.PathToInsert(task.Value),
        TaskKind.Seek => tree.PathToFind(task.Value),
        _ => tree.PathToDelete(task.Value)
    };

    public static float GroveTime(int seedsDone) => System.Math.Max(3.5f, 9f - seedsDone * 0.25f);
}
