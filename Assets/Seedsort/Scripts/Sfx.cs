using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source, soft, music, last;
    static AudioClip drop, wrong, grow, win, lose, click, thump;
    static AudioClip[] steps;

    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static float Pluck(float t, float k, float f) => (Tone(t, f) + 0.4f * Tone(t, f * 2f) + 0.15f * Tone(t, f * 3f)) * Mathf.Exp(-k * 7f) * 0.2f;

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        soft = holder.AddComponent<AudioSource>();
        soft.playOnAwake = false;
        last = holder.AddComponent<AudioSource>();
        (last.loop, last.playOnAwake) = (true, false);
        holder.AddComponent<Ticker>().tick = Turn;

        float[] scale = { 392f, 440f, 493.9f, 587.3f, 659.3f, 784f, 880f, 987.8f };
        steps = new AudioClip[scale.Length];
        for (int i = 0; i < scale.Length; i++)
        {
            float f = scale[i];
            steps[i] = Make(0.35f, (t, k) => Pluck(t, k, f));
        }
        drop = Make(0.3f, (t, k) => Tone(t, Mathf.Lerp(900f, 300f, k)) * (1f - k) * 0.15f);
        wrong = Make(0.3f, (t, k) => (Tone(t, 196f) + Tone(t, 207.7f)) * (1f - k) * 0.15f);
        grow = Make(0.7f, (t, k) =>
        {
            float f = k < 0.15f ? 523.3f : k < 0.3f ? 659.3f : 784f;
            return Pluck(t, Mathf.Repeat(k, 0.15f) * 3f, f) * (k < 0.3f ? 1f : Mathf.Exp(-(k - 0.3f) * 3f));
        });
        win = Make(1.6f, (t, k) =>
        {
            float[] notes = { 523.3f, 659.3f, 784f, 1046.5f, 1318.5f };
            int i = Mathf.Min(4, (int)(k * 7f));
            return Pluck(t, k * 7f - i, notes[i]) * (i == 4 ? Mathf.Exp(-(k - 0.57f) * 3f) * 5f : 1f) * 0.9f;
        });
        lose = Make(1.2f, (t, k) => Pluck(t, k * 0.6f, Mathf.Lerp(392f, 196f, k)));
        click = Make(0.08f, (t, k) => (Random.value * 2f - 1f) * Mathf.Exp(-k * 9f) * 0.18f + Tone(t, 620f) * Mathf.Exp(-k * 14f) * 0.08f);
        thump = Make(0.35f, (t, k) => (Tone(t, Mathf.Lerp(140f, 60f, k)) * 0.5f + (Random.value * 2f - 1f) * Mathf.Exp(-k * 25f) * 0.4f) * Mathf.Exp(-k * 6f) * 0.5f);
        music = holder.AddComponent<AudioSource>();
        (music.loop, music.playOnAwake) = (true, false);
        Levels();
    }

    static AudioClip song;

    public static void Song(AudioClip clip)
    {
        Ensure();
        if (song == clip && music.isPlaying) return;
        song = clip;
        (last, music) = (music, last);
        music.clip = clip;
        music.volume = 0f;
        if (clip) music.Play(); else music.Stop();
    }

    /// One song leaves while the other comes in.
    static void Turn()
    {
        float d = Time.unscaledDeltaTime * 0.8f, full = Save.Music * 0.7f * (Time.timeScale > 0f ? 1f : 0.45f);
        music.volume = Mathf.MoveTowards(music.volume, full, d);
        if (!last.isPlaying) return;
        last.volume = Mathf.MoveTowards(last.volume, 0f, d);
        if (last.volume <= 0f) last.Stop();
    }

    public static void Levels() { Ensure(); source.volume = soft.volume = Save.Sound; }

    static AudioClip Make(float seconds, System.Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate, i / (float)n), -1f, 1f);
        var clip = AudioClip.Create("sfx", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip) => source.PlayOneShot(clip);

    public static void Init() => Ensure();
    public static void Drop() { Ensure(); Play(drop); }
    public static void Step(int i) { Ensure(); Play(steps[Mathf.Clamp(i, 0, steps.Length - 1)]); }
    public static void Wrong() { Ensure(); Play(wrong); }
    public static void Grow() { Ensure(); Play(grow); }
    public static void Win() { Ensure(); Play(win); }
    public static void Lose() { Ensure(); Play(lose); }
    public static void Click() { Ensure(); soft.pitch = Random.Range(0.9f, 1.1f); soft.PlayOneShot(click); }
    public static void Petal(int i) => Step(2 + i * 2);
    public static void Thump() { Ensure(); Play(thump); }
}
