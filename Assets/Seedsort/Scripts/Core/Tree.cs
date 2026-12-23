using System;
using System.Collections.Generic;
using System.Linq;

namespace Seeds.Core
{
    public sealed class Node
    {
        public int value;
        /// Only the letters of a trie have it.
        public string text;
        public Node left, right, parent;
        public List<Node> kids;
        public bool red, end, mark;

        public string Label => text ?? value.ToString();
        public bool Leaf => left == null && right == null;
        public Node Side(bool l) => l ? left : right;
        public IEnumerable<Node> Children { get { if (kids != null) return kids; return new[] { left, right }.Where(n => n != null); } }
    }

    /// The tree itself. What it lets you do depends on who uses it.
    public sealed class Tree
    {
        public Node root;
        /// The heap keeps its seeds in rows, one after the other.
        public readonly List<Node> rows = new List<Node>();

        public static int Height(Node n) => n == null ? 0 : 1 + n.Children.Select(Height).DefaultIfEmpty(0).Max();
        public static int Lean(Node n) => Height(n.right) - Height(n.left);
        public static int Count(Node n) => n == null ? 0 : 1 + n.Children.Sum(Count);

        /// The shortest a tree with this many seeds can be.
        public static int Best(int count) { int h = 0; while ((1 << h) - 1 < count) h++; return h; }

        public Node Find(int v) { var n = root; while (n != null && n.value != v) n = v < n.value ? n.left : n.right; return n; }

        public Node Grow(int v, Node under)
        {
            var n = new Node { value = v, parent = under };
            if (under == null) root = n; else if (v < under.value) under.left = n; else under.right = n;
            return n;
        }

        public Node Grow(int v)
        {
            Node under = null;
            for (var n = root; n != null; n = v < n.value ? n.left : n.right) { if (n.value == v) return null; under = n; }
            return Grow(v, under);
        }

        void Swap(Node old, Node now)
        {
            if (old.parent == null) root = now; else if (old.parent.left == old) old.parent.left = now; else old.parent.right = now;
            if (now != null) now.parent = old.parent;
        }

        public static Node Low(Node n) { while (n?.left != null) n = n.left; return n; }
        public static Node High(Node n) { while (n?.right != null) n = n.right; return n; }

        public void Cut(Node n)
        {
            if (n.left == null) Swap(n, n.right);
            else if (n.right == null) Swap(n, n.left);
            else
            {
                var s = Low(n.right);
                if (s.parent != n) { Swap(s, s.right); s.right = n.right; s.right.parent = s; }
                Swap(n, s);
                s.left = n.left;
                s.left.parent = s;
                s.red = n.red;
            }
        }

        /// The child on the other side goes up and this one goes down.
        public Node Turn(Node n, bool toLeft)
        {
            var up = toLeft ? n.right : n.left;
            var middle = toLeft ? up.left : up.right;
            Swap(n, up);
            if (toLeft) { up.left = n; n.right = middle; } else { up.right = n; n.left = middle; }
            n.parent = up;
            if (middle != null) middle.parent = n;
            return up;
        }

        public Node After(int v) { Node best = null; for (var n = root; n != null;) if (n.value > v) { best = n; n = n.left; } else n = n.right; return best; }
        public Node Before(int v) { Node best = null; for (var n = root; n != null;) if (n.value < v) { best = n; n = n.right; } else n = n.left; return best; }

        // ---- the heap -------------------------------------------------------------------------------

        public void Row()
        {
            root = rows.Count > 0 ? rows[0] : null;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].parent = i == 0 ? null : rows[(i - 1) / 2];
                rows[i].left = 2 * i + 1 < rows.Count ? rows[2 * i + 1] : null;
                rows[i].right = 2 * i + 2 < rows.Count ? rows[2 * i + 2] : null;
            }
        }

        public void Trade(Node a, Node b) { int i = rows.IndexOf(a), j = rows.IndexOf(b); (rows[i], rows[j]) = (b, a); Row(); }

        // ---- walks and drawing ----------------------------------------------------------------------

        public static List<Node> Walk(Node root, string how)
        {
            var all = new List<Node>();
            void Go(Node n)
            {
                if (n == null) return;
                if (how == "pre") all.Add(n);
                Go(how == "reverse" ? n.right : n.left);
                if (how == "in" || how == "reverse") all.Add(n);
                Go(how == "reverse" ? n.left : n.right);
                if (how == "post") all.Add(n);
            }
            if (how != "level") { Go(root); return all; }
            var queue = new Queue<Node>();
            if (root != null) queue.Enqueue(root);
            while (queue.Count > 0) { var n = queue.Dequeue(); all.Add(n); foreach (var c in n.Children) queue.Enqueue(c); }
            return all;
        }

        /// Where to draw every seed: how far to the side, in seeds, and how deep.
        public static Dictionary<Node, (float x, int depth)> Layout(Node root)
        {
            var at = new Dictionary<Node, (float x, int depth)>();
            float next = 0f;
            void Go(Node n, int depth)
            {
                if (n == null) return;
                if (n.kids == null) { Go(n.left, depth + 1); at[n] = (next++, depth); Go(n.right, depth + 1); return; }
                foreach (var k in n.kids) Go(k, depth + 1);
                at[n] = (n.kids.Count == 0 ? next++ : (at[n.kids[0]].x + at[n.kids[n.kids.Count - 1]].x) / 2f, depth);
            }
            Go(root, 0);
            if (at.Count == 0) return at;
            float middle = (at.Values.Min(p => p.x) + at.Values.Max(p => p.x)) / 2f;
            foreach (var n in at.Keys.ToList()) at[n] = (at[n].x - middle, at[n].depth);
            return at;
        }
    }
}
