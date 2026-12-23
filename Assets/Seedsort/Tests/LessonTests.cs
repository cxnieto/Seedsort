using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Seeds.Core;
using UnityEditor;

public class LessonTests
{
    static Herbarium Book => AssetDatabase.LoadAssetAtPath<Herbarium>("Assets/Seedsort/Data/Herbarium.asset");

    static void Solve(Lesson l) { for (int i = 0; i < 5000 && !l.Over; i++) l.Solve(); Assert.IsTrue(l.Over); }

    /// The rules that each kind of tree has to keep.
    static void Healthy(Lesson l)
    {
        var all = Tree.Walk(l.tree.root, "level");
        foreach (var n in all) foreach (var c in n.Children) Assert.AreSame(n, c.parent);
        if (l.kind == Kind.Trie) return;
        if (l.kind == Kind.Heap) { foreach (var n in all) if (n.parent != null) Assert.Less(n.parent.value, n.value); return; }
        CollectionAssert.IsOrdered(Tree.Walk(l.tree.root, "in").Select(n => n.value));
        if (l.kind == Kind.Avl) Assert.IsTrue(all.All(n => Math.Abs(Tree.Lean(n)) < 2));
        if (l.kind != Kind.RedBlack) return;
        Assert.IsFalse(l.tree.root.red);
        Assert.IsFalse(all.Any(n => n.red && n.Children.Any(c => c.red)));
        var blacks = new HashSet<int>();
        void Down(Node n, int b) { if (n == null) { blacks.Add(b); return; } Down(n.left, b + (n.red ? 0 : 1)); Down(n.right, b + (n.red ? 0 : 1)); }
        Down(l.tree.root, 0);
        Assert.AreEqual(1, blacks.Count);
    }

    [Test]
    public void EveryPlateCanBeFinished([NUnit.Framework.Range(0, 59)] int plate)
    {
        var l = new Lesson(Book.Plate(plate).line);
        Solve(l);
        Healthy(l);
        Assert.AreEqual(3, l.Stars);
        Assert.Greater(l.asked, 3);
    }

    [Test]
    public void TheGroveNeverBreaksATree([Values] Kind kind)
    {
        for (int s = 0; s < 30; s++)
        {
            int left = 40;
            var l = new Grower(s).Make(kind, 5, () => left-- > 0, 14);
            Solve(l);
            Healthy(l);
        }
    }

    [Test]
    public void TheDayIsTheSameForEverybody()
    {
        Lesson[] a = Grower.Day(20261223), b = Grower.Day(20261223);
        for (int i = 0; i < 3; i++)
        {
            Solve(a[i]);
            Solve(b[i]);
            Assert.AreEqual(a[i].asked, b[i].asked);
            CollectionAssert.AreEqual(Tree.Walk(a[i].tree.root, "level").Select(n => n.Label), Tree.Walk(b[i].tree.root, "level").Select(n => n.Label));
        }
    }

    [Test]
    public void AWrongAnswerCostsAFlowerAndAsksAgain()
    {
        var l = new Lesson("bst 50 | plant 30");
        var q = l.Now;
        Assert.IsFalse(l.Answer(2));
        Assert.AreSame(q, l.Now);
        Assert.IsTrue(l.Answer(0));
        Assert.IsTrue(l.Over);
        Assert.AreEqual(2, l.Stars);
    }

    [Test]
    public void TheSuccessorTakesThePlace()
    {
        var l = new Lesson("bst 50 30 70 20 40 60 80 65 | prune 50");
        l.Solve();
        Assert.IsTrue(l.Now.Taps);
        Assert.AreEqual(60, l.Now.goal.value);
        l.Solve();
        Assert.AreEqual(60, l.tree.root.value);
        Healthy(l);
    }

    [Test]
    public void WalksComeInTheRightOrder()
    {
        string Walk(string how) => string.Join(" ", Tree.Walk(new Lesson("bst 40 20 60 10 30 | find 40").tree.root, how).Select(n => n.value));
        Assert.AreEqual("10 20 30 40 60", Walk("in"));
        Assert.AreEqual("40 20 10 30 60", Walk("pre"));
        Assert.AreEqual("10 30 20 60 40", Walk("post"));
        Assert.AreEqual("40 20 60 10 30", Walk("level"));
        Assert.AreEqual("60 40 30 20 10", Walk("reverse"));
    }

    [Test]
    public void NoTwoSeedsAreDrawnInTheSamePlace()
    {
        foreach (int p in Enumerable.Range(0, Profile.Plates))
        {
            var l = new Lesson(Book.Plate(p).line);
            Solve(l);
            var at = Tree.Layout(l.tree.root);
            Assert.AreEqual(at.Count, at.Values.Distinct().Count());
        }
    }

    [Test]
    public void EveryTrophyCanBeWon()
    {
        var p = new Profile { planted = 1000, pruned = 40, found = 80, walked = 30, turned = 40, taken = 30, words = 30, painted = 40, streak = 100, clean = 20, grove = 50, dailies = 7, garden = 25 };
        for (int i = 0; i < Profile.Plates; i++) p.flowers[i] = 3;
        Assert.AreEqual(Feats.All.Length, Feats.Check(p).Count);
        Assert.AreEqual(8, p.Grown);
    }
}
