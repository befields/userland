// Music and sound effects, synthesized at start-up (no audio files). The tunes are original, written for this game.
using System.Collections.Generic;
using UnityEngine;

public sealed class Synth : MonoBehaviour
{
    const int Rate = 22050;
    AudioSource music, sfx;
    readonly Dictionary<string, AudioClip> clips = new();
    string playing;
    public bool musicOn = true, sfxOn = true;

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>(); music.loop = true; music.volume = 0.32f; music.playOnAwake = false;
        sfx = gameObject.AddComponent<AudioSource>(); sfx.volume = 0.5f; sfx.playOnAwake = false;
    }

    static float Note(int semis) => 440f * Mathf.Pow(2f, (semis - 9) / 12f); // 0 = C4 (well, the C below A4)

    // A tiny tracker: each voice is a list of (step, semitone, length in steps); -99 = rest.
    AudioClip Track(string name, float bpm, int steps, (int[] notes, int octave, int wave, float vol)[] voices, bool hats)
    {
        float stepLen = 60f / bpm / 4f; int n = Mathf.CeilToInt(steps * stepLen * Rate); var d = new float[n];
        foreach (var (notes, octave, wave, vol) in voices)
        {
            for (int s = 0; s < steps; s++)
            {
                int semi = notes[s % notes.Length]; if (semi == -99) continue;
                int len = 1; while (s + len < steps && notes[(s + len) % notes.Length] == -1) len++;
                if (semi == -1) continue;
                float f = Note(semi + 12 * octave); int a = (int)(s * stepLen * Rate), b = Mathf.Min(n, (int)((s + len) * stepLen * Rate));
                for (int i = a; i < b; i++)
                {
                    float t = (i - a) / (float)Rate, ph = f * t, env = Mathf.Min(1f, t * 60f) * Mathf.Exp(-t * (wave == 1 ? 2.2f : 4.5f));
                    float w = wave == 0 ? (ph % 1f < .5f ? 1f : -1f) * .5f : wave == 1 ? (Mathf.Abs((ph % 1f) * 4f - 2f) - 1f) : Mathf.Sin(ph * 6.2832f);
                    d[i] += w * env * vol;
                }
            }
        }
        if (hats)
        {
            uint r = 12345;
            for (int s = 0; s < steps; s += 2)
            {
                int a = (int)(s * stepLen * Rate), len = (int)(.03f * Rate);
                for (int i = 0; i < len && a + i < n; i++) { r ^= r << 13; r ^= r >> 17; r ^= r << 5; d[a + i] += ((r & 0xffff) / 32768f - 1f) * .05f * (1f - i / (float)len) * (s % 8 == 4 ? 1.6f : 1f); }
            }
        }
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(d[i], -1f, 1f);
        return Clip(name, d);
    }

    // The samples go in through the reader callback, which Unity calls while it creates the clip. On the web, SetData
    // after Create never reaches the browser's audio buffer, so a clip filled that way plays silence.
    static AudioClip Clip(string name, float[] d)
    {
        int pos = 0;
        return AudioClip.Create(name, d.Length, 1, Rate, false,
            buf => { for (int i = 0; i < buf.Length; i++) buf[i] = pos < d.Length ? d[pos++] : 0f; },
            p => pos = p);
    }

    AudioClip Fx(string name, float dur, System.Func<float, float> f)
    {
        int n = (int)(dur * Rate); var d = new float[n];
        for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1, 1);
        return Clip(name, d);
    }

    static float Sq(float ph) => (ph % 1f) < .5f ? .5f : -.5f;

    public void Build()
    {
        const int R = -99, H = -1;
        // "Fresh Process" (home): calm, bright, C major pentatonic.
        int[] lead1 = { 12, H, 16, H, 19, H, 16, 14, 12, H, H, H, 9, H, 12, H, 14, H, 16, H, 14, H, 12, 9, 7, H, H, H, R, R, R, R,
                        12, H, 16, H, 19, H, 21, 19, 16, H, H, H, 14, H, 16, H, 19, H, 16, H, 14, H, 12, H, 12, H, H, H, R, R, R, R };
        int[] bass1 = { 0, H, R, 0, 7, H, R, 7, 9, H, R, 9, 5, H, 7, H };
        clips["home"] = Track("home", 104, 64, new[] { (lead1, 0, 0, .22f), (bass1, -2, 1, .32f) }, true);
        // "Unit Files" (vault): A minor arpeggios, steady.
        int[] arp = { 9, 12, 16, 12, 9, 12, 16, 21, 5, 9, 12, 9, 5, 9, 12, 17, 7, 11, 14, 11, 7, 11, 14, 19, 4, 8, 11, 8, 4, 8, 11, 16 };
        int[] bass2 = { 9, H, H, H, H, H, H, H, 5, H, H, H, H, H, H, H, 7, H, H, H, H, H, H, H, 4, H, H, H, H, H, H, H };
        clips["vault"] = Track("vault", 96, 64, new[] { (arp, 0, 2, .18f), (bass2, -2, 1, .3f) }, false);
        // "Auto-Restart" (boss): D minor, driving.
        int[] bass3 = { 2, 2, 14, 2, 2, 14, 2, 13, 2, 2, 14, 2, 0, 0, 12, 0, -2, -2, 10, -2, -2, 10, -2, 9, -3, -3, 9, -3, 1, 1, 13, 1 };
        int[] lead3 = { 14, H, H, 17, H, H, 21, H, 19, H, 17, H, 16, H, 17, H, 14, H, H, 12, H, H, 10, H, 9, H, H, H, 13, H, H, H };
        clips["boss"] = Track("boss", 142, 64, new[] { (bass3, -1, 0, .2f), (lead3, 0, 0, .16f) }, true);

        clips["blip"] = Fx("blip", .05f, t => Sq(t * 880) * .5f * (1 - t / .05f));
        clips["zap"] = Fx("zap", .16f, t => Sq(t * (1400 - t * 5000)) * .5f * (1 - t / .16f));
        clips["hit"] = Fx("hit", .18f, t => (Mathf.PerlinNoise(t * 3000, 0) * 2 - 1) * .7f * (1 - t / .18f));
        clips["hurt"] = Fx("hurt", .25f, t => Sq(t * (300 - t * 600)) * .6f * (1 - t / .25f));
        clips["pickup"] = Fx("pickup", .45f, t => Sq(t * Note(t < .1f ? 12 : t < .2f ? 16 : t < .3f ? 19 : 24)) * .45f * (1 - t / .45f));
        clips["door"] = Fx("door", .5f, t => Mathf.Sin(t * 6.2832f * (120 + t * 500)) * .5f * (1 - t / .5f));
        clips["error"] = Fx("error", .22f, t => Sq(t * 110) * .5f * (1 - t / .22f));
        clips["split"] = Fx("split", .2f, t => Sq(t * (600 + t * 3000)) * .4f * (1 - t / .2f));
        clips["ok"] = Fx("ok", .3f, t => Sq(t * Note(t < .12f ? 19 : 24)) * .4f * (1 - t / .3f));
    }

    // The music never stops: Music off mutes it. On the web, a Play right after a Stop on the same source is
    // sometimes dropped, which left Music on silent.
    public void Music(string name)
    {
        if (!clips.ContainsKey(name)) return;
        music.mute = !musicOn;
        if (playing == name && music.isPlaying) return;
        playing = name; music.clip = clips[name]; music.Play();
    }
    public void SetMusic(bool on) { musicOn = on; music.mute = !on; if (on && playing != null && !music.isPlaying) { music.clip = clips[playing]; music.Play(); } }
    public void Play(string name) { if (sfxOn && clips.TryGetValue(name, out var c)) sfx.PlayOneShot(c); }
    public void Pause(bool p) { if (p) music.Pause(); else music.UnPause(); }
}
