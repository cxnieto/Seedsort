using System.Collections.Generic;

public enum Step { Left, Right, Here }

public class SeedTree
{
    public class Node
    {
        public int Value;
        public Node Left, Right, Parent;
        public int Depth => Parent == null ? 0 : Parent.Depth + 1;
    }

    public Node Root { get; private set; }
    public int Count { get; private set; }

    public static SeedTree From(IEnumerable<int> values)
    {
        var t = new SeedTree();
        foreach (int v in values) t.Insert(v);
        return t;
    }

    public Node Find(int value)
    {
        var n = Root;
        while (n != null && n.Value != value) n = value < n.Value ? n.Left : n.Right;
        return n;
    }

    public bool Contains(int value) => Find(value) != null;

    public Node Insert(int value)
    {
        if (Contains(value)) return null;
        var node = new Node { Value = value };
        Count++;
        if (Root == null) return Root = node;
        var n = Root;
        while (true)
        {
            if (value < n.Value)
            {
                if (n.Left == null) { n.Left = node; break; }
                n = n.Left;
            }
            else
            {
                if (n.Right == null) { n.Right = node; break; }
                n = n.Right;
            }
        }
        node.Parent = n;
        return node;
    }

    public static Node Successor(Node node)
    {
        var n = node.Right;
        while (n?.Left != null) n = n.Left;
        return n;
    }

    public bool Delete(int value)
    {
        var node = Find(value);
        if (node == null) return false;
        if (node.Left != null && node.Right != null)
        {
            var s = Successor(node);
            node.Value = s.Value;
            node = s;
        }
        var child = node.Left ?? node.Right;
        if (child != null) child.Parent = node.Parent;
        if (node.Parent == null) Root = child;
        else if (node.Parent.Left == node) node.Parent.Left = child;
        else node.Parent.Right = child;
        Count--;
        return true;
    }

    public int Height() => Height(Root);

    static int Height(Node n) => n == null ? 0 : 1 + System.Math.Max(Height(n.Left), Height(n.Right));

    public List<int> InOrder()
    {
        var list = new List<int>();
        void Walk(Node n)
        {
            if (n == null) return;
            Walk(n.Left);
            list.Add(n.Value);
            Walk(n.Right);
        }
        Walk(Root);
        return list;
    }

    public List<Step> PathToInsert(int value)
    {
        var steps = new List<Step>();
        for (var n = Root; n != null; n = value < n.Value ? n.Left : n.Right)
            steps.Add(value < n.Value ? Step.Left : Step.Right);
        return steps;
    }

    public List<Step> PathToFind(int value)
    {
        var steps = new List<Step>();
        for (var n = Root; n != null; n = value < n.Value ? n.Left : n.Right)
        {
            if (n.Value == value)
            {
                steps.Add(Step.Here);
                return steps;
            }
            steps.Add(value < n.Value ? Step.Left : Step.Right);
        }
        return steps;
    }

    public List<Step> PathToDelete(int value)
    {
        var steps = PathToFind(value);
        var node = Find(value);
        if (node == null || node.Left == null || node.Right == null) return steps;
        steps.RemoveAt(steps.Count - 1);
        steps.Add(Step.Right);
        for (var n = node.Right; n.Left != null; n = n.Left) steps.Add(Step.Left);
        steps.Add(Step.Here);
        return steps;
    }

    public Node Min() => Extreme(true);

    public Node Max() => Extreme(false);

    Node Extreme(bool left)
    {
        var n = Root;
        while (n != null && (left ? n.Left : n.Right) != null) n = left ? n.Left : n.Right;
        return n;
    }

    public Node Next(int value)
    {
        var node = Find(value);
        if (node == null) return null;
        if (node.Right != null) return Successor(node);
        Node last = null;
        for (var n = Root; n != node; n = value < n.Value ? n.Left : n.Right)
            if (value < n.Value) last = n;
        return last;
    }

    public List<Step> PathToNext(int value)
    {
        var node = Find(value);
        var next = Next(value);
        if (next == null) return new List<Step>();
        if (node.Right == null) return PathToFind(next.Value);
        var steps = PathToFind(value);
        steps.RemoveAt(steps.Count - 1);
        steps.Add(Step.Right);
        for (var n = node.Right; n.Left != null; n = n.Left) steps.Add(Step.Left);
        steps.Add(Step.Here);
        return steps;
    }

    public static int BestHeight(int count)
    {
        int h = 0;
        while ((1 << h) - 1 < count) h++;
        return h;
    }

    public Dictionary<Node, (float x, int depth)> Layout()
    {
        var result = new Dictionary<Node, (float, int)>();
        int index = 0;
        void Walk(Node n, int depth)
        {
            if (n == null) return;
            Walk(n.Left, depth + 1);
            result[n] = (index++, depth);
            Walk(n.Right, depth + 1);
        }
        Walk(Root, 0);
        float center = (index - 1) / 2f;
        var centered = new Dictionary<Node, (float x, int depth)>();
        foreach (var kv in result) centered[kv.Key] = (kv.Value.Item1 - center, kv.Value.Item2);
        return centered;
    }
}
