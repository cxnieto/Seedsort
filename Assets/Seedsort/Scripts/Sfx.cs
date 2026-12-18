using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source, music;
    static AudioClip drop, wrong, grow, win, lose, click, thump;
    static AudioClip[] steps;
    static float volume = 1f;

    public static float Volume
    {
        get => volume;
        set
        {
            volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("Seedsort.Volume", volume);
        }
    }

    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static float Pluck(float t, float k, float f) => (Tone(t, f) + 0.4f * Tone(t, f * 2f) + 0.15f * Tone(t, f * 3f)) * Mathf.Exp(-k * 7f) * 0.2f;

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        volume = PlayerPrefs.GetFloat("Seedsort.Volume", 0.8f);
        AudioListener.volume = volume;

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
        music.loop = true;
        music.playOnAwake = false;
        music.volume = 0.5f;
        music.clip = Garden();
    }

    static AudioClip Garden()
    {
        const int rate = 22050;
        const float beat = 60f / 76f;
        int[] bass = { 50, 45, 47, 43, 50, 45, 43, 45 };
        int[] tune =
        {
            74, 0, 76, 0, 78, 0, 81, 0, 76, 0, 0, 0, 74, 0, 71, 0, 73, 0, 74, 0, 76, 0, 69, 0, 71, 0, 0, 0, 0, 0, 0, 0,
            78, 0, 76, 0, 74, 0, 71, 0, 74, 0, 0, 0, 76, 0, 78, 0, 79, 0, 78, 0, 76, 0, 73, 0, 74, 0, 0, 0, 0, 0, 0, 0
        };
        int length = Mathf.RoundToInt(bass.Length * 4 * beat * rate);
        var data = new float[length];
        void Note(float at, int key, float seconds, float gain, float decay)
        {
            float f = 440f * Mathf.Pow(2f, (key - 69) / 12f);
            int start = Mathf.RoundToInt(at * rate), n = Mathf.RoundToInt(seconds * rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                data[(start + i) % length] += (Tone(t, f) + 0.3f * Tone(t, f * 2.01f) + 0.08f * Tone(t, f * 3f)) * Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * decay) * gain;
            }
        }
        for (int bar = 0; bar < bass.Length; bar++)
        {
            float start = bar * 4 * beat;
            Note(start, bass[bar], 3f, 0.13f, 1.2f);
            Note(start + beat * 2f, bass[bar] + 7, 2f, 0.06f, 1.6f);
            for (int i = 0; i < 8; i++)
                if (tune[bar * 8 + i] > 0) Note(start + beat * i * 0.5f, tune[bar * 8 + i], 2f, 0.07f, 2.6f);
        }
        var clip = AudioClip.Create("garden", length, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void Music(bool on)
    {
        Ensure();
        if (!on) music.Stop();
        else if (!music.isPlaying) music.Play();
    }

    static AudioClip Make(float seconds, System.Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate, i / (float)n), -1f, 1f);
        var clip = AudioClip.Create("sfx", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float jitter = 0f)
    {
        source.pitch = 1f + Random.Range(-jitter, jitter);
        source.PlayOneShot(clip);
    }

    public static void Init() => Ensure();
    public static void Drop() { Ensure(); Play(drop); }
    public static void Step(int i) { Ensure(); Play(steps[Mathf.Clamp(i, 0, steps.Length - 1)]); }
    public static void Wrong() { Ensure(); Play(wrong); }
    public static void Grow() { Ensure(); Play(grow); }
    public static void Win() { Ensure(); Play(win); }
    public static void Lose() { Ensure(); Play(lose); }
    public static void Click() { Ensure(); Play(click, 0.1f); }
    public static void Thump() { Ensure(); Play(thump); }
}
