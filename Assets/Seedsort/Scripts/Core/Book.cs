using System;
using System.Collections.Generic;
using System.Linq;

namespace Seeds.Core
{
    public sealed class Dice
    {
        uint s;
        public Dice(int seed) { s = (uint)seed * 2654435769u + 1u; Raw(); Raw(); }
        uint Raw() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public int Next(int n) => (int)(Raw() % (uint)n);
        public float Value => (Raw() & 0xFFFFFF) / 16777216f;
    }

    /// Tasks that nobody wrote: the grove, the plate of the day.
    public sealed class Grower
    {
        static readonly string[] words = { "car", "cat", "can", "cap", "cane", "cart", "care", "dot", "dog", "do", "den", "deer", "pea", "pear", "pin", "pine", "pinto", "plum", "sea", "seed", "set", "sun", "son", "tea", "ten", "tent", "tree", "trim" };
        readonly Dice d;
        public Lesson lesson;
        public Grower(int seed) { d = new Dice(seed); }

        public string Start(Kind k, int size)
        {
            if (k == Kind.Trie) return "trie " + string.Join(" ", words.OrderBy(_ => d.Value).Take(4));
            string name = k switch { Kind.Avl => "avl", Kind.Heap => "heap", Kind.RedBlack => "rb", Kind.Walk => "walk", _ => "bst" };
            var used = new List<int> { 35 + d.Next(30) };
            while (used.Count < size) { int v = 1 + d.Next(98); if (!used.Contains(v)) used.Add(v); }
            return name + " " + string.Join(" ", used);
        }

        int New() { int v; do v = 1 + d.Next(98); while (Tree.Walk(lesson.tree.root, "level").Any(n => n.value == v)); return v; }

        public string Task(int most)
        {
            var all = Tree.Walk(lesson.tree.root, "in");
            float r = d.Value;
            switch (lesson.kind)
            {
                case Kind.Heap: return all.Count >= most || all.Count > 4 && r < 0.4f ? "take" : "plant " + New();
                case Kind.Avl: case Kind.RedBlack: return "plant " + New();
                case Kind.Walk: return new[] { "in", "pre", "post", "level", "reverse" }[d.Next(5)];
                case Kind.Trie: return (r < 0.55f ? "plant " : "find ") + words[d.Next(words.Length)];
            }
            if (all.Count == 0) return "plant " + New();
            int Any() => all[d.Next(all.Count)].value;
            if (all.Count >= most || all.Count >= 6 && r < 0.2f) return "prune " + Any();
            if (all.Count >= 5 && r < 0.28f) return d.Next(2) == 0 ? "least" : "most";
            if (all.Count >= 5 && r < 0.4f) return d.Next(2) == 0 ? "next " + all[d.Next(all.Count - 1)].value : "before " + all[1 + d.Next(all.Count - 1)].value;
            if (all.Count >= 4 && r < 0.58f) return "find " + (d.Value < 0.6f ? Any() : New());
            return "plant " + New();
        }

        /// Three short lessons with three different trees.
        public static Lesson[] Day(int day)
        {
            var d = new Dice(day);
            var kinds = new[] { Kind.Bst, Kind.Walk, Kind.Avl, Kind.Heap, Kind.RedBlack, Kind.Trie }.OrderBy(_ => d.Value).Take(3).ToArray();
            return kinds.Select((k, i) =>
            {
                var g = new Grower(day + 77 * (i + 1));
                int left = k == Kind.Walk ? 2 : 3;
                return g.Make(k, k == Kind.Walk ? 9 : k == Kind.Avl || k == Kind.RedBlack ? 5 : 7, () => left-- > 0, 12);
            }).ToArray();
        }

        public Lesson Make(Kind k, int size, Func<bool> more, int most)
        {
            string start = Start(k, size);
            // the first task needs the tree, and the tree asks for the first task as soon as it is there
            bool born = false;
            var l = new Lesson(start, () => born && more() ? Task(most) : null);
            lesson = l;
            born = true;
            l.Wake();
            return l;
        }
    }

    [Serializable]
    public class Profile
    {
        public const int Chapters = 8, Plates = 60;
        /// The first plate of each chapter, and the end.
        public static readonly int[] First = { 0, 8, 15, 22, 29, 37, 45, 53, 60 };

        public int[] flowers = new int[Plates], best = new int[Plates];
        public int planted, pruned, found, walked, turned, taken, words, painted, answers, slips, streak, grove, groveKinds, dailyDay, dailyBest, dailies, clean, garden, lessons;
        public List<int> feats = new List<int>();
        public string bed = "";

        public static int ChapterOf(int plate) { int c = 0; while (plate >= First[c + 1]) c++; return c; }
        public static int Size(int c) => First[c + 1] - First[c];
        public int Flowers => flowers.Sum();
        public int In(int c) => Enumerable.Range(First[c], Size(c)).Sum(i => flowers[i]);
        /// A plate opens with the one before it, and a chapter when half of the one before is done.
        public bool Open(int p)
        {
            int c = ChapterOf(p);
            if (p == First[c]) return ChapterOpen(c);
            return flowers[p - 1] > 0 || flowers[p] > 0;
        }
        public bool ChapterOpen(int c) => c == 0 || Enumerable.Range(First[c - 1], Size(c - 1)).Count(i => flowers[i] > 0) * 2 >= Size(c - 1) || flowers[First[c]] > 0;
        /// How big its plant is in the greenhouse, from 0 to 4.
        public int Growth(int c) { int f = In(c), all = Size(c) * 3; return f == 0 ? 0 : f >= all ? 4 : 1 + f * 3 / all; }
        public int Grown => Enumerable.Range(0, Chapters).Count(c => Growth(c) == 4);

        /// Counts a task when it is finished.
        public void Note(Kind k, string doing)
        {
            switch (doing)
            {
                case "plant": planted++; if (k == Kind.Trie) words++; if (k == Kind.RedBlack) painted++; break;
                case "prune": pruned++; break;
                case "take": taken++; break;
                case "find": case "least": case "most": case "next": case "before": case "count": found++; break;
                case "": break;
                default: walked++; break;
            }
        }

        public void Close(Lesson l) { answers += l.asked; slips += l.mistakes; streak = Math.Max(streak, l.bestStreak); lessons++; if (l.mistakes == 0 && l.asked > 0) clean++; }

        public bool Book(int plate, Lesson l)
        {
            Close(l);
            int s = l.Stars;
            bool more = s > flowers[plate];
            flowers[plate] = Math.Max(flowers[plate], s);
            return more;
        }

        /// A thousand points, less the slips and the time.
        public static int DayScore(int mistakes, float seconds) => Math.Max(10, 1000 - mistakes * 60 - (int)(seconds * 2f));
    }

    public sealed class Feat
    {
        public readonly string Name, Text;
        public readonly int Goal;
        public readonly Func<Profile, int> Now;
        public Feat(string name, string text, int goal, Func<Profile, int> now) { Name = name; Text = text; Goal = goal; Now = now; }
    }

    public static class Feats
    {
        static int Done(Profile p, int c) => Enumerable.Range(Profile.First[c], Profile.Size(c)).Count(i => p.flowers[i] > 0);
        static Feat Chapter(string name, string text, int c) => new Feat(name, text, Profile.Size(c), p => Done(p, c));

        public static readonly Feat[] All =
        {
            new Feat("First seed", "Plant a seed", 1, p => p.planted),
            Chapter("Green fingers", "Finish the plates of Plant", 0),
            Chapter("Good eyes", "Finish the plates of Find", 1),
            Chapter("Climber", "Finish the plates of Climb", 2),
            Chapter("Steady shears", "Finish the plates of Prune", 3),
            Chapter("Stroller", "Finish the plates of Walk", 4),
            Chapter("Upright", "Finish the plates of Balance", 5),
            Chapter("Top of the heap", "Finish the plates of Heap", 6),
            Chapter("Collector", "Finish the plates of Rare species", 7),
            new Feat("Posy", "Press 30 flowers", 30, p => p.Flowers),
            new Feat("Bouquet", "Press 90 flowers", 90, p => p.Flowers),
            new Feat("Whole meadow", "Press the 180 flowers", 180, p => p.Flowers),
            new Feat("In bloom", "Grow a plant of the greenhouse to the end", 1, p => p.Grown),
            new Feat("Full greenhouse", "Grow the eight plants to the end", 8, p => p.Grown),
            new Feat("Sower", "Plant 200 seeds", 200, p => p.planted),
            new Feat("Forester", "Plant 1000 seeds", 1000, p => p.planted),
            new Feat("Gardener", "Prune 40 seeds", 40, p => p.pruned),
            new Feat("Botanist", "Find 80 seeds", 80, p => p.found),
            new Feat("Long walk", "Walk 30 trees", 30, p => p.walked),
            new Feat("Lumberjack", "Straighten 40 trees", 40, p => p.turned),
            new Feat("Always the smallest", "Take 30 seeds from a heap", 30, p => p.taken),
            new Feat("Lexicon", "Plant 30 words", 30, p => p.words),
            new Feat("Two colours", "Plant 40 red seeds", 40, p => p.painted),
            new Feat("Sure hand", "Answer 25 in a row", 25, p => p.streak),
            new Feat("Without looking", "Answer 100 in a row", 100, p => p.streak),
            new Feat("Not a blot", "Finish 20 lessons without a slip", 20, p => p.clean),
            new Feat("Night gardener", "Finish 20 tasks in the Grove", 20, p => p.grove),
            new Feat("Old growth", "Finish 50 tasks in the Grove", 50, p => p.grove),
            new Feat("Every morning", "Do the plate of the day 7 times", 7, p => p.dailies),
            new Feat("Own garden", "Plant 25 seeds in the free garden", 25, p => p.garden)
        };

        public static List<int> Check(Profile p)
        {
            var fresh = new List<int>();
            for (int i = 0; i < All.Length; i++) if (!p.feats.Contains(i) && All[i].Now(p) >= All[i].Goal) { p.feats.Add(i); fresh.Add(i); }
            return fresh;
        }
    }
}
