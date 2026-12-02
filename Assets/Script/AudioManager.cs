using UnityEngine;

// ระบบเสียง : เพลงพื้นหลัง (BGM) + SFX เก็บเหรียญ / โดน damage / ได้กุญแจ
// - ไม่ต้องมีไฟล์เสียงก็ใช้ได้ : สคริปต์สร้างเสียงให้อัตโนมัติตอนเริ่มเกม
// - อยากใช้เสียงของตัวเอง : ลากไฟล์ .wav/.mp3 ใส่ช่อง Coin Clip / Damage Clip / Key Clip ได้เลย
// - ไม่ต้องวางลง scene เองก็ได้ (ถูกสร้างอัตโนมัติตอนเรียกใช้ครั้งแรก)
//   แต่ถ้าอยากตั้งค่าใน Inspector ให้รัน Tools > Week11 > Build UI in Current Scene
//   หรือสร้าง GameObject เปล่า ๆ แล้ว Add Component AudioManager
public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("Clips (ว่างไว้ = ใช้เสียงที่สร้างอัตโนมัติ)")]
    public AudioClip coinClip;
    public AudioClip damageClip;
    public AudioClip keyClip;
    public AudioClip bgmClip;          // เพลงพื้นหลัง (ว่าง = ใช้เพลงที่สร้างอัตโนมัติ)

    [Header("Background Music")]
    public bool playBgmOnStart = true;
    [Range(0f, 1f)] public float bgmVolume = 0.25f;
    [Range(0f, 1f)] public float bgmVolumeWhenPaused = 0.08f; // ลดเสียงเพลงตอน Pause

    [Header("Volume")]
    [Range(0f, 1f)] public float masterVolume = 0.8f;
    [Range(0f, 1f)] public float coinVolume = 0.6f;
    [Range(0f, 1f)] public float damageVolume = 0.9f;
    [Range(0f, 1f)] public float keyVolume = 0.8f;

    private AudioSource source;
    private AudioSource bgmSource;
    private AudioClip genCoin, genDamage, genKey, genBgm;
    private const int Rate = 44100;

    public static AudioManager Instance
    {
        get
        {
            if (instance == null) instance = FindFirstObjectByType<AudioManager>();
            if (instance == null) instance = new GameObject("AudioManager").AddComponent<AudioManager>();
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject); // เพลงเล่นต่อเนื่องแม้กด Restart (โหลด scene ซ้ำ)
        SetupSource();
    }

    private void Start()
    {
        if (playBgmOnStart) PlayBgm();
    }

    private void Update()
    {
        if (bgmSource == null) return;
        var gm = Gamemanager.instance;
        bool paused = gm != null && gm.isPaused;
        float target = (paused ? bgmVolumeWhenPaused : bgmVolume) * masterVolume;
        bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, target, 2f * Time.unscaledDeltaTime);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void SetupSource()
    {
        if (source != null) return;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f; // 2D sound

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.volume = bgmVolume * masterVolume;
    }

    // ---------- เพลงพื้นหลัง ----------
    public void PlayBgm()
    {
        SetupSource();
        var clip = bgmClip != null ? bgmClip : (genBgm ??= BuildBgm());
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;
        bgmSource.clip = clip;
        bgmSource.Play();
    }

    public void StopBgm()
    {
        if (bgmSource != null) bgmSource.Stop();
    }

    // ---------- เรียกใช้ ----------
    public void PlayCoin()   { Play(coinClip   != null ? coinClip   : (genCoin   ??= BuildCoin()),   coinVolume); }
    public void PlayDamage() { Play(damageClip != null ? damageClip : (genDamage ??= BuildDamage()), damageVolume); }
    public void PlayKey()    { Play(keyClip    != null ? keyClip    : (genKey    ??= BuildKey()),    keyVolume); }

    private void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;
        SetupSource();
        source.PlayOneShot(clip, volume * masterVolume); // เล่นได้แม้ Time.timeScale = 0
    }

    // ---------- สร้างเสียงอัตโนมัติ ----------
    // เพลงพื้นหลัง : 8 ห้อง (16 วินาที) วน loop  คอร์ด C - Am - F - G  ทำนองสบาย ๆ
    private static AudioClip BuildBgm()
    {
        const float bar = 2f; // 1 ห้อง = 2 วินาที (120 BPM)
        var d = new float[(int)(16f * Rate)];

        float[] bass = { 130.81f, 110.00f, 87.31f, 98.00f }; // C3 A2 F2 G2
        float[][] chord =
        {
            new[] { 261.63f, 329.63f, 392.00f, 523.25f }, // C
            new[] { 220.00f, 261.63f, 329.63f, 440.00f }, // Am
            new[] { 349.23f, 440.00f, 523.25f, 440.00f }, // F
            new[] { 392.00f, 493.88f, 587.33f, 493.88f }, // G
        };
        int[] arp = { 0, 1, 2, 3, 2, 1, 2, 1 };
        float[] pent = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f }; // C D E G A
        int[][] melody =
        {
            new[] { 2, 3, 2, 0 }, new[] { 3, 4, 3, 2 },
            new[] { 4, 3, 2, 3 }, new[] { 2, 0, 2, -1 },
            new[] { 3, 4, 3, 1 }, new[] { 4, 3, 2, 0 },
            new[] { 1, 3, 1, 0 }, new[] { 2, 1, 0, -1 },
        };

        for (int b = 0; b < 8; b++)
        {
            float t0 = b * bar;
            int c = b / 2;

            // เบส : โน้ตครึ่งตัว 2 ตัวต่อห้อง
            AddTone(d, t0,        0.9f, bass[c], 0.32f, 2.5f, 0.25f, 0.05f);
            AddTone(d, t0 + 1.0f, 0.9f, bass[c], 0.28f, 2.5f, 0.25f, 0.05f);

            // อาร์เปจโจ : ตัวเขบ็ต 8 ตัวต่อห้อง
            for (int i = 0; i < 8; i++)
                AddTone(d, t0 + i * 0.25f, 0.25f, chord[c][arp[i]], 0.10f, 6f, 0.30f, 0.10f);

            // ทำนองหลัก : ตัวควอเตอร์ 4 ตัวต่อห้อง (-1 = พัก)
            for (int i = 0; i < 4; i++)
            {
                int n = melody[b][i];
                if (n < 0) continue;
                AddTone(d, t0 + i * 0.5f, 0.48f, pent[n], 0.15f, 3.5f, 0.15f, 0f);
            }
        }
        return ToClip("bgm_loop", d);
    }

    // เหรียญ : โน้ตสั้น ๆ 2 ตัวไต่ขึ้น (ติ๊ง!)
    private static AudioClip BuildCoin()
    {
        var d = new float[(int)(0.34f * Rate)];
        AddTone(d, 0.00f, 0.09f, 987.77f, 0.6f, 4f, 0.30f, 0.10f);   // B5
        AddTone(d, 0.08f, 0.26f, 1318.51f, 0.6f, 11f, 0.30f, 0.10f); // E6
        return ToClip("sfx_coin", d);
    }

    // กุญแจ : arpeggio 4 โน้ตไต่ขึ้น เสียงกริ๊งคล้ายระฆัง
    private static AudioClip BuildKey()
    {
        var d = new float[(int)(0.70f * Rate)];
        float[] notes = { 1046.5f, 1318.5f, 1568.0f, 2093.0f }; // C6 E6 G6 C7
        for (int i = 0; i < notes.Length; i++)
            AddTone(d, i * 0.085f, 0.36f, notes[i], 0.38f, 7f, 0.45f, 0.20f);
        return ToClip("sfx_key", d);
    }

    // โดน damage : เสียงทุ้มไหล่ลง + noise กระแทก
    private static AudioClip BuildDamage()
    {
        float dur = 0.34f;
        var d = new float[(int)(dur * Rate)];
        var rng = new System.Random(1234); // fix seed -> เสียงเหมือนเดิมทุกครั้ง
        float phase = 0f, lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)Rate;
            float freq = Mathf.Lerp(240f, 60f, t / dur);
            phase += freq / Rate;
            float saw = 2f * (phase - Mathf.Floor(phase)) - 1f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float raw = saw * 0.6f + noise * 0.5f * Mathf.Exp(-t * 14f);
            lp += (raw - lp) * 0.35f; // low-pass ให้เสียงนุ่มลง ไม่แสบหู
            float env = Mathf.Exp(-t * 8f) * Mathf.Min(1f, t / 0.002f) * Mathf.Min(1f, (dur - t) / 0.02f);
            d[i] = lp * env;
        }
        return ToClip("sfx_damage", d);
    }

    private static void AddTone(float[] d, float start, float len, float freq, float vol,
        float decay, float h2, float h3)
    {
        int s = (int)(start * Rate);
        int n = (int)(len * Rate);
        float twoPi = Mathf.PI * 2f;
        for (int i = 0; i < n && s + i < d.Length; i++)
        {
            float t = i / (float)Rate;
            float env = Mathf.Exp(-decay * t)
                        * Mathf.Min(1f, t / 0.003f)          // attack กันเสียงแตก
                        * Mathf.Min(1f, (len - t) / 0.012f); // release
            float w = Mathf.Sin(twoPi * freq * t)
                    + h2 * Mathf.Sin(twoPi * freq * 2f * t)
                    + h3 * Mathf.Sin(twoPi * freq * 3f * t);
            d[s + i] += vol * env * w;
        }
    }

    private static AudioClip ToClip(string name, float[] d)
    {
        float peak = 0f;
        for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
        if (peak > 0.95f)
        {
            float k = 0.95f / peak;
            for (int i = 0; i < d.Length; i++) d[i] *= k;
        }
        var clip = AudioClip.Create(name, d.Length, 1, Rate, false);
        clip.SetData(d, 0);
        return clip;
    }
}
