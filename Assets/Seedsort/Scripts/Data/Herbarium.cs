using System.Linq;
using Seeds.Core;
using UnityEngine;

/// The whole book.
[CreateAssetMenu(menuName = "Seedsort/Herbarium")]
public class Herbarium : ScriptableObject
{
    public ChapterCard[] chapters;
    public AudioClip menuSong, groveSong;

    public ChapterCard.Plate Plate(int i) { int c = Profile.ChapterOf(i); return chapters[c].plates[i - Profile.First[c]]; }
    public static string Roman(int n)
    {
        string s = "";
        foreach (var (v, r) in new[] { (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I") }) while (n >= v) { s += r; n -= v; }
        return s;
    }
}
