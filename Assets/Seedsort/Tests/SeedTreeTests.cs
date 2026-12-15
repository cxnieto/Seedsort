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
                if (task.Kind != TaskKind.Plant && t.Count > 0) Assert.IsNotEmpty(path);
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
}
