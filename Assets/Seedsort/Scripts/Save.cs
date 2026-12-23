using Seeds.Core;
using UnityEngine;

public static class Save
{
    const string Key = "Seedsort.v3.Profile";
    static Profile me;

    public static Profile Me => me ??= PlayerPrefs.HasKey(Key) ? JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key)) : new Profile();
    public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Me)); PlayerPrefs.Save(); }
    public static void Clear() { me = new Profile(); Write(); }

    public static float Music { get => PlayerPrefs.GetFloat("Seedsort.Music", 0.6f); set => PlayerPrefs.SetFloat("Seedsort.Music", value); }
    public static float Sound { get => PlayerPrefs.GetFloat("Seedsort.Volume", 0.8f); set => PlayerPrefs.SetFloat("Seedsort.Volume", value); }
    /// Dotted circles where a seed would fit.
    public static bool Spots { get => PlayerPrefs.GetInt("Seedsort.Spots", 1) == 1; set => PlayerPrefs.SetInt("Seedsort.Spots", value ? 1 : 0); }
    public static bool Calm { get => PlayerPrefs.GetInt("Seedsort.Calm", 0) == 1; set => PlayerPrefs.SetInt("Seedsort.Calm", value ? 1 : 0); }
    public static bool Big { get => PlayerPrefs.GetInt("Seedsort.Big", 0) == 1; set => PlayerPrefs.SetInt("Seedsort.Big", value ? 1 : 0); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => me = null;
}
