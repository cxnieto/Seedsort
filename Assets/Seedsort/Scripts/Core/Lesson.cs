using System;
using System.Collections.Generic;
using System.Linq;

namespace Seeds.Core
{
    public enum Kind { Bst, Walk, Avl, Heap, RedBlack, Trie }

    /// One thing to decide: a tag to pick, or a seed to touch.
    public sealed class Question
    {
        public string ask, arg = "";
        public string[] tags;
        public int right;
        public Node goal, at;
        /// What to say when it goes wrong, and the two things it talks about.
        public string why, one = "", two = "";
        public bool slots;
        public bool Taps => goal != null;
    }

    /// Asks one question after another about a tree, and changes the tree as they are answered.
    public sealed class Lesson
    {
        public static readonly string[] Sides = { "Smaller", "Here", "Bigger" }, Turns = { "Turn left", "Turn right", "Left, then right", "Right, then left" };

        public readonly Kind kind;
        public readonly Tree tree = new Tree();
        /// Writes how much every seed leans next to it.
        public readonly bool notes;
        public readonly int tasks;
        public int task, asked, mistakes, streak, bestStreak;
        public string doing = "", subject = "";
        /// The seeds visited so far in a walk.
        public readonly List<Node> trail = new List<Node>();
        /// The seed that the last answer moved or planted.
        public Node fresh;
        /// Null while something moves by itself: call Go after a moment.
        public Question Now { get; private set; }
        public bool Over { get; private set; }

        readonly Func<string> source;
        IEnumerator<Question> steps;

        public Lesson(string line) : this(line.Split('|')[0], Lines(line), line.Split('|').Length - 1) { }

        static Func<string> Lines(string line) { var parts = line.Split('|'); int i = 0; return () => ++i < parts.Length ? parts[i].Trim() : null; }

        /// The source gives the next task every time, or null when there are no more.
        public Lesson(string start, Func<string> source, int tasks = 0)
        {
            var words = start.Split(' ').Where(w => w != "").ToArray();
            kind = words[0] switch { "bst" => Kind.Bst, "walk" => Kind.Walk, "avl" => Kind.Avl, "heap" => Kind.Heap, "rb" => Kind.RedBlack, "trie" => Kind.Trie, _ => throw new FormatException("what is " + words[0]) };
            this.source = source;
            this.tasks = tasks;
            if (kind == Kind.Trie) tree.root = new Node { text = "·", kids = new List<Node>() };
            foreach (string w in words.Skip(1))
            {
                if (w == "notes") { notes = true; continue; }
                // the first seeds are planted without asking
                steps = Task("plant " + w);
                while (steps.MoveNext()) { }
            }
            fresh = null;
            steps = null;
            Next();
        }

        void Next()
        {
            string t = source();
            trail.Clear();
            foreach (var n in Tree.Walk(tree.root, "level")) n.mark = false;
            if (t == null) { Now = null; doing = ""; steps = null; Over = tasks > 0 || !waits; return; }
            task++;
            steps = Task(t);
            Go();
        }

        /// The garden has no list of tasks: it waits until somebody asks for one.
        public bool waits;
        /// Asks the source again after there was nothing to do.
        public void Wake() { Over = false; Next(); }
        public void Do(string t) { task++; trail.Clear(); steps = Task(t); Over = false; Go(); }

        public void Go()
        {
            if (steps == null) return;
            if (steps.MoveNext()) { Now = steps.Current; return; }
            Now = null;
            Next();
        }

        public bool Answer(int tag) => Now != null && !Now.Taps && Close(tag == Now.right);
        public bool Tap(Node n) => Now != null && Now.Taps && Close(n == Now.goal);

        bool Close(bool right)
        {
            asked++;
            if (!right) { mistakes++; streak = 0; return false; }
            bestStreak = Math.Max(bestStreak, ++streak);
            Go();
            return true;
        }

        public void Solve() { if (Now == null) Go(); else if (Now.Taps) Tap(Now.goal); else Answer(Now.right); }

        /// Three flowers without a slip, and fewer when the slips are many for what was asked.
        public static int Flowers(int mistakes, int asked) => mistakes == 0 ? 3 : mistakes <= Math.Max(1, asked / 12) ? 2 : mistakes <= Math.Max(3, asked / 5) ? 1 : 0;
        public int Stars => Flowers(mistakes, asked - mistakes);

        // ---- the tasks ------------------------------------------------------------------------------

        static readonly Question Pause = null;

        IEnumerator<Question> Task(string t)
        {
            var w = t.Split(' ');
            doing = w[0];
            subject = w.Length > 1 ? w[1] : "";
            if (kind == Kind.Trie) return Letters(w[0], subject.ToLowerInvariant());
            int v = w.Length > 1 && int.TryParse(w[1], out int k) ? k : 0;
            if (kind == Kind.Walk && w[0] != "plant") return Walks(w[0]);
            if (kind == Kind.Heap) return w[0] == "take" ? Take() : Climb(v);
            switch (w[0])
            {
                case "plant": return Plant(v);
                case "find": return Seek(v);
                case "least": return Path(Tree.Low(tree.root));
                case "most": return Path(Tree.High(tree.root));
                case "next": return Path(tree.After(v));
                case "before": return Path(tree.Before(v));
                case "prune": return Prune(v);
                default: throw new FormatException("what is " + t);
            }
        }

        Question Side(Node n, int v, bool here = false)
        {
            int right = here ? 1 : v < n.value ? 0 : 2;
            return new Question { ask = null, tags = Sides, right = right, at = n, slots = true, why = right == 0 ? "{0} is smaller than {1}" : right == 2 ? "{0} is bigger than {1}" : "You are already there", one = v.ToString(), two = n.value.ToString() };
        }

        IEnumerator<Question> Plant(int v)
        {
            Node under = null;
            for (var n = tree.root; n != null; n = v < n.value ? n.left : n.right)
            {
                under = n;
                yield return Side(n, v, n.value == v);
                if (n.value == v) yield break;
            }
            fresh = tree.Grow(v, under);
            if (kind == Kind.Avl) { yield return Pause; var e = Balance(fresh); while (e.MoveNext()) yield return e.Current; }
            else if (kind == Kind.RedBlack) { fresh.red = true; yield return Pause; var e = Paint(fresh); while (e.MoveNext()) yield return e.Current; }
        }

        IEnumerator<Question> Seek(int v)
        {
            for (var n = tree.root; n != null; n = v < n.value ? n.left : n.right)
            {
                yield return Side(n, v, n.value == v);
                fresh = n;
                if (n.value == v) yield break;
            }
        }

        IEnumerator<Question> Path(Node goal)
        {
            for (var n = tree.root; n != null; n = goal.value < n.value ? n.left : n.right)
            {
                var q = Side(n, goal.value, n == goal);
                q.why = n == goal ? "It is this one" : q.right == 0 ? "There is a better one among the smaller" : "There is a better one among the bigger";
                yield return q;
                if (n == goal) { fresh = n; yield break; }
            }
        }

        IEnumerator<Question> Prune(int v)
        {
            var e = Seek(v);
            while (e.MoveNext()) yield return e.Current;
            var n = tree.Find(v);
            if (n == null) yield break;
            if (n.left != null && n.right != null)
            {
                var heir = Tree.Low(n.right);
                yield return new Question { ask = "Who takes the place of {0}?", arg = v.ToString(), goal = heir, at = n, why = "The smallest of the bigger ones" };
                fresh = heir;
            }
            else fresh = n.left ?? n.right ?? n.parent;
            tree.Cut(n);
        }

        IEnumerator<Question> Walks(string how)
        {
            foreach (var n in Tree.Walk(tree.root, how))
            {
                yield return new Question
                {
                    ask = trail.Count == 0 ? "Touch the first seed" : "And the next one?", goal = n,
                    why = how switch { "pre" => "First the seed, then its left side, then its right side", "in" => "Left side, the seed, right side: from small to big", "reverse" => "Right side, the seed, left side: from big to small", "post" => "Both sides first, and the seed at the end", _ => "Row by row, from left to right" }
                };
                n.mark = true;
                trail.Add(n);
                fresh = n;
            }
        }

        // ---- a tree that stays level ----------------------------------------------------------------

        static Node Fallen(Node from) { for (var n = from; n != null; n = n.parent) if (Math.Abs(Tree.Lean(n)) > 1) return n; return null; }

        static int Which(Node n, Node down)
        {
            bool l = down.value < n.value;
            var kid = n.Side(l);
            bool ll = down.value < kid.value;
            return l ? ll ? 1 : 2 : ll ? 3 : 0;
        }

        Question Choose(Node n, int which) => new Question { ask = "How do you straighten {0}?", arg = n.Label, tags = Turns, right = which, at = n, why = which < 2 ? "The three are in a line: one turn is enough" : "The three make a bend: undo the bend first" };

        IEnumerator<Question> Spin(Node n, int which)
        {
            if (which == 2) { tree.Turn(n.left, true); yield return Pause; }
            if (which == 3) { tree.Turn(n.right, false); yield return Pause; }
            fresh = tree.Turn(n, which == 0 || which == 3);
        }

        IEnumerator<Question> Balance(Node planted)
        {
            var bad = Fallen(planted);
            yield return new Question { ask = "Does the tree stand straight?", tags = new[] { "It is straight", "It leans too much" }, right = bad == null ? 0 : 1, why = bad == null ? "No side is taller than the other by two" : "One side of {0} is taller by two", one = bad?.Label ?? "" };
            if (bad == null) yield break;
            yield return new Question { ask = "Which seed leans? Touch the lowest one", goal = bad, why = "Go up from the new seed until one side is taller by two" };
            int which = Which(bad, planted);
            yield return Choose(bad, which);
            var e = Spin(bad, which);
            while (e.MoveNext()) yield return e.Current;
            yield return Pause;
        }

        // ---- a tree in two colours ------------------------------------------------------------------

        static readonly string[] fixes = { "Nothing", "Paint the root black", "Repaint the three", "Turn" };

        IEnumerator<Question> Paint(Node z)
        {
            while (true)
            {
                Node p = z.parent, g = p?.parent, uncle = g == null ? null : g.left == p ? g.right : g.left;
                int right = p == null ? 1 : !p.red ? 0 : uncle != null && uncle.red ? 2 : 3;
                if (p == null && !z.red) yield break;
                yield return new Question
                {
                    ask = "{0} is red. What does the tree need?", arg = z.Label, tags = fixes, right = right, at = z,
                    why = right switch { 0 => "Its parent is black, so all is well", 1 => "The root is always black", 2 => "Two reds in a row and a red uncle: the red goes up", _ => "Two reds in a row and a black uncle, or none" }
                };
                if (right == 0) yield break;
                if (right == 1) { z.red = false; fresh = z; yield break; }
                if (right == 2) { p.red = uncle.red = false; g.red = true; fresh = z = g; yield return Pause; if (g.parent == null) { continue; } continue; }
                int which = Which(g, z);
                yield return Choose(g, which);
                var e = Spin(g, which);
                while (e.MoveNext()) yield return e.Current;
                fresh.red = false;
                g.red = true;
                yield return Pause;
                yield break;
            }
        }

        // ---- the smallest on top --------------------------------------------------------------------

        IEnumerator<Question> Climb(int v)
        {
            var n = new Node { value = v };
            tree.rows.Add(n);
            tree.Row();
            fresh = n;
            yield return Pause;
            while (n.parent != null)
            {
                bool up = n.value < n.parent.value;
                yield return new Question { ask = "Does {0} climb?", arg = n.Label, tags = new[] { "It climbs", "It stays" }, right = up ? 0 : 1, at = n, why = up ? "{0} is smaller than {1}" : "{0} is bigger than {1}", one = n.Label, two = n.parent.Label };
                if (!up) yield break;
                tree.Trade(n, n.parent);
                yield return Pause;
            }
        }

        IEnumerator<Question> Take()
        {
            if (tree.rows.Count == 0) yield break;
            yield return new Question { ask = "Touch the smallest seed", goal = tree.root, why = "In a heap the smallest is always on top" };
            var last = tree.rows[tree.rows.Count - 1];
            if (tree.rows.Count > 1)
                yield return new Question { ask = "Which seed goes up to the empty place?", goal = last, why = "The last one of the last row, so that no hole is left" };
            tree.rows.RemoveAt(tree.rows.Count - 1);
            if (tree.rows.Count > 0) tree.rows[0] = last;
            tree.Row();
            fresh = last;
            yield return Pause;
            while (!last.Leaf && tree.rows.Contains(last))
            {
                var low = last.right != null && last.right.value < last.left.value ? last.right : last.left;
                int right = low.value > last.value ? 1 : low == last.left ? 0 : 2;
                yield return new Question { ask = "Does {0} go down?", arg = last.Label, tags = new[] { "Down to the left", "It stays", "Down to the right" }, right = right, at = last, why = right == 1 ? "Both of its children are bigger" : "It trades places with the smaller child, {0}", one = low.Label };
                if (right == 1) yield break;
                tree.Trade(last, low);
                yield return Pause;
            }
        }

        // ---- words ----------------------------------------------------------------------------------

        static int Words(Node n) => (n.end ? 1 : 0) + n.kids.Sum(Words);

        IEnumerator<Question> Letters(string what, string word)
        {
            var n = tree.root;
            if (what == "count")
            {
                foreach (char c in word) n = n.kids.First(k => k.text == c.ToString());
                int right = Words(n), low = Math.Max(0, right - 1 - word.Length % 3);
                fresh = n;
                yield return new Question { ask = "How many words begin with {0}?", arg = word.ToUpperInvariant(), tags = Enumerable.Range(low, 4).Select(i => i.ToString()).ToArray(), right = right - low, at = n, why = "Count the marked leaves below that branch" };
                yield break;
            }
            for (int i = 0; i < word.Length; i++)
            {
                string c = word[i].ToString();
                var next = n.kids.FirstOrDefault(k => k.text == c);
                yield return new Question
                {
                    ask = "The next letter is {0}", arg = c.ToUpperInvariant(), tags = new[] { "Follow its branch", what == "plant" ? "Grow a new leaf" : "The word is not here" }, right = next != null ? 0 : 1, at = n,
                    why = next != null ? "There is already a branch with {0}" : "No branch here has {0}", one = c.ToUpperInvariant()
                };
                if (next == null)
                {
                    if (what != "plant") yield break;
                    next = new Node { text = c, parent = n, kids = new List<Node>() };
                    int at = n.kids.TakeWhile(k => string.CompareOrdinal(k.text, c) < 0).Count();
                    n.kids.Insert(at, next);
                }
                fresh = n = next;
            }
            if (what == "plant") { n.end = true; yield break; }
            yield return new Question { ask = "And {0}, is it a word here?", arg = word.ToUpperInvariant(), tags = new[] { "It is a word", "Only a beginning" }, right = n.end ? 0 : 1, at = n, why = n.end ? "Its last leaf is marked" : "Its last leaf has no mark" };
        }
    }
}
