using System;
using UnityEngine;

/// One chapter of the herbarium: its plates, its plant and the colour of its page.
[CreateAssetMenu(menuName = "Seedsort/Chapter")]
public class ChapterCard : ScriptableObject
{
    [Serializable]
    public class Plate
    {
        public string title;
        [Tooltip("The kind of tree, the seeds it starts with, and the tasks with a | between them. Lesson.cs knows the words")] [TextArea(1, 4)] public string line;
    }

    public string title, plant;
    [TextArea] public string text;
    [Tooltip("The four drawings of the plant as it grows")] public Sprite[] growth;
    [Tooltip("Tint of the stains on the paper")] public Color wash = Color.white;
    public AudioClip song;
    public Plate[] plates;
}
