using System;
using System.Linq;
using NUnit.Framework;

public class SeedTreeTests
{
    static readonly int[] Sample = { 50, 30, 70, 20, 40, 60, 80 };

    [Test]
    public void InOrderIsSorted()
    {
        var t = SeedTree.From(new[] { 42, 17, 65, 9, 31, 50, 88, 25 });
        CollectionAssert.AreEqual(new[] { 9, 17, 25, 31, 42, 50, 65, 88 }, t.InOrder());
    }

    [Test]
    public void DuplicatesAreRejected()
    {
        var t = SeedTree.From(Sample);
        Assert.IsNull(t.Insert(40));
        Assert.AreEqual(7, t.Count);
    }

    [Test]
    public void InsertPathFollowsComparisons()
    {
        var t = SeedTree.From(Sample);
        CollectionAssert.AreEqual(new[] { Step.Right, Step.Left, Step.Right }, t.PathToInsert(65));
        CollectionAssert.AreEqual(new Step[0], new SeedTree().PathToInsert(5));
    }

    [Test]
    public void FindPathEndsHereOrRunsOut()
    {
        var t = SeedTree.From(Sample);
        CollectionAssert.AreEqual(new[] { Step.Left, Step.Right, Step.Here }, t.PathToFind(40));
        CollectionAssert.AreEqual(new[] { Step.Left, Step.Right, Step.Right }, t.PathToFind(45));
    }

    [Test]
    public void DeletingLeafOneChildAndTwoChildren()
    {
        var t = SeedTree.From(Sample);
        Assert.IsTrue(t.Delete(20));
        Assert.IsTrue(t.Delete(30));
        Assert.AreEqual(40, t.Root.Left.Value);
        Assert.IsTrue(t.Delete(50));
        Assert.AreEqual(60, t.Root.Value);
        CollectionAssert.AreEqual(new[] { 40, 60, 70, 80 }, t.InOrder());
        Assert.IsFalse(t.Delete(999));
    }

    [Test]
    public void DeletingTheOnlyRootEmptiesTheTree()
    {
        var t = SeedTree.From(new[] { 7 });
        Assert.IsTrue(t.Delete(7));
        Assert.IsNull(t.Root);
        Assert.AreEqual(0, t.Count);
    }

    [Test]
    public void DeletePathWalksToTheSuccessor()
    {
        var t = SeedTree.From(new[] { 50, 30, 70, 20, 40, 60, 80, 65, 75 });
        CollectionAssert.AreEqual(new[] { Step.Right, Step.Left, Step.Here }, t.PathToDelete(50));
        CollectionAssert.AreEqual(new[] { Step.Left, Step.Left, Step.Here }, t.PathToDelete(20));
    }

    [Test]
    public void SortedInsertsMakeATallTree()
    {
        Assert.AreEqual(5, SeedTree.From(new[] { 1, 2, 3, 4, 5 }).Height());
        Assert.AreEqual(3, SeedTree.From(Sample).Height());
    }

    [Test]
    public void LayoutIsCenteredAndOrdered()
    {
        var t = SeedTree.From(Sample);
        var layout = t.Layout();
        Assert.AreEqual(0f, layout[t.Root].x);
        Assert.Less(layout[t.Root.Left].x, layout[t.Root.Right].x);
        Assert.AreEqual(2, layout[t.Find(80)].depth);
    }

    [Test]
    public void EveryLevelIsSolvable()
    {
        foreach (var level in Chapters.All)
        {
            var t = SeedTree.From(level.Start);
            foreach (var task in level.Tasks)
            {
                var path = Chapters.Path(t, task);
                if (task.Kind == TaskKind.Plant) Assert.IsNotNull(t.Insert(task.Value), $"{level.Name}: {task.Value}");
                if (task.Kind == TaskKind.Prune) Assert.IsTrue(t.Delete(task.Value), $"{level.Name}: {task.Value}");
                if (task.Kind != TaskKind.Plant && t.Count > 0) Assert.IsNotEmpty(path, $"{level.Name}: {task.Kind} {task.Value}");
                if (task.Kind is TaskKind.Next or TaskKind.Least or TaskKind.Most) Assert.AreEqual(Step.Here, path[^1], level.Name);
            }
            Assert.LessOrEqual(t.Height(), 6, level.Name);
        }
    }

    [Test]
    public void StarsAndGroveClock()
    {
        Assert.AreEqual(3, Chapters.Stars(0));
        Assert.AreEqual(0, Chapters.Stars(5));
        Assert.Greater(Chapters.GroveTime(0), Chapters.GroveTime(20));
        Assert.GreaterOrEqual(Chapters.GroveTime(999), 3.5f);
    }

    [Test]
    public void SmallestAndBiggestSitAtTheEdges()
    {
        var t = SeedTree.From(Sample);
        Assert.AreEqual(20, t.Min().Value);
        Assert.AreEqual(80, t.Max().Value);
        Assert.IsNull(new SeedTree().Min());
        CollectionAssert.AreEqual(new[] { Step.Left, Step.Left, Step.Here }, Chapters.Path(t, new SeedTask(TaskKind.Least, 0)));
        CollectionAssert.AreEqual(new[] { Step.Here }, Chapters.Path(SeedTree.From(new[] { 5, 9 }), new SeedTask(TaskKind.Least, 0)));
    }

    [Test]
    public void NextMatchesTheSortedOrder()
    {
        var t = SeedTree.From(new[] { 50, 30, 70, 20, 40, 60, 80, 35, 45, 65 });
        var sorted = t.InOrder();
        for (int i = 0; i < sorted.Count - 1; i++) Assert.AreEqual(sorted[i + 1], t.Next(sorted[i]).Value);
        Assert.IsNull(t.Next(80));
        Assert.IsNull(t.Next(33));
    }

    [Test]
    public void NextPathGoesRightThenLeftOrBackUp()
    {
        var t = SeedTree.From(new[] { 50, 30, 70, 20, 40, 60, 80, 35, 45, 65 });
        CollectionAssert.AreEqual(new[] { Step.Left, Step.Right, Step.Left, Step.Here }, t.PathToNext(30));
        CollectionAssert.AreEqual(new[] { Step.Here }, t.PathToNext(45));
        CollectionAssert.AreEqual(new[] { Step.Left, Step.Here }, t.PathToNext(20));
        CollectionAssert.IsEmpty(t.PathToNext(80));
    }

    [TestCase(0, 0)]
    [TestCase(1, 1)]
    [TestCase(3, 2)]
    [TestCase(7, 3)]
    [TestCase(8, 4)]
    public void BestHeightIsTheBalancedOne(int count, int expected)
    {
        Assert.AreEqual(expected, SeedTree.BestHeight(count));
    }

    [Test]
    public void RandomTasksAreAlwaysPlayable()
    {
        var random = new Random(3);
        var t = SeedTree.From(new[] { 50 });
        for (int i = 0; i < 400; i++)
        {
            var task = Chapters.RandomTask(t, () => (float)random.NextDouble(), 15);
            var path = Chapters.Path(t, task);
            Assert.IsNotEmpty(path, $"{task.Kind} {task.Value}");
            if (task.Kind == TaskKind.Plant) Assert.IsNotNull(t.Insert(task.Value));
            if (task.Kind == TaskKind.Prune && t.Count > 1) t.Delete(task.Value);
            Assert.LessOrEqual(t.Count, 15);
        }
    }
}
