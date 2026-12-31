using Seeds.Core;
using UnityEngine;

public static class Save
{
    const string Key = "Seedsort.v3.Profile";
    static Profile me;

    public static Profile Me => me ??= Read();

    /// A profile that cannot be read starts again instead of keeping the book closed.
    static Profile Read()
    {
        try
        {
            var p = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key));
            if (p != null && p.flowers?.Length == Profile.Plates) return p;
        }
        catch (System.ArgumentException e) { Debug.LogWarning("Could not read the profile: " + e.Message); }
        return new Profile();
    }

    public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Me)); PlayerPrefs.Save(); }
    public static void Clear() { me = new Profile(); Write(); }

    public static float Music { get => PlayerPrefs.GetFloat("Seedsort.Music", 0.6f); set => PlayerPrefs.SetFloat("Seedsort.Music", value); }
    public static float Sound { get => PlayerPrefs.GetFloat("Seedsort.Volume", 0.8f); set => PlayerPrefs.SetFloat("Seedsort.Volume", value); }
    /// Dotted circles where a seed would fit.
    public static bool Spots { get => PlayerPrefs.GetInt("Seedsort.Spots", 1) == 1; set => PlayerPrefs.SetInt("Seedsort.Spots", value ? 1 : 0); }
    public static bool Calm { get => PlayerPrefs.GetInt("Seedsort.Calm", 0) == 1; set => PlayerPrefs.SetInt("Seedsort.Calm", value ? 1 : 0); }
    public static bool Big { get => PlayerPrefs.GetInt("Seedsort.Big", 0) == 1; set => PlayerPrefs.SetInt("Seedsort.Big", value ? 1 : 0); }

    /// Follows the screen, or runs at 120 at most: drawings on paper do not need a thousand frames.
    public static bool Sync { get => PlayerPrefs.GetInt("Seedsort.Sync", 1) == 1; set { PlayerPrefs.SetInt("Seedsort.Sync", value ? 1 : 0); Pace(); } }
    public static void Pace() { QualitySettings.vSyncCount = Sync ? 1 : 0; Application.targetFrameRate = 120; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => me = null;
}
