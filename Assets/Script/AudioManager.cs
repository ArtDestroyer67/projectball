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

    [Header("More sounds (empty = generated automatically, or drop your own file in)")]
    [Tooltip("Player")] public AudioClip jumpClip, slamStartClip, slamLandClip, dashClip, impulseClip;
    [Tooltip("Enemies / gore")] public AudioClip hitClip;
    public AudioClip[] splatClips;
    [Tooltip("Boss")] public AudioClip bossIntroClip, bossWarningClip, bossShootClip, bossHitClip, explosionClip;
    [Tooltip("Game flow / UI")] public AudioClip winClip, loseClip, clickClip;

    [Header("Background Music")]
    public bool playBgmOnStart = true;
    [Range(0f, 1f)] public float bgmVolume = 0.25f;
    [Range(0f, 1f)] public float bgmVolumeWhenPaused = 0.08f; // ลดเสียงเพลงตอน Pause

    [Header("Volume")]
    [Range(0f, 1f)] public float masterVolume = 0.8f;
    [Range(0f, 1f)] public float coinVolume = 0.6f;
    [Range(0f, 1f)] public float damageVolume = 0.9f;
    [Range(0f, 1f)] public float keyVolume = 0.8f;
    [Range(0f, 1f)] public float jumpVolume = 0.35f;
    [Range(0f, 1f)] public float slamVolume = 0.9f;
    [Range(0f, 1f)] public float grappleVolume = 0.6f;
    [Range(0f, 1f)] public float hitVolume = 0.7f;
    [Range(0f, 1f)] public float splatVolume = 0.85f;
    [Range(0f, 1f)] public float bossVolume = 0.7f;
    [Range(0f, 1f)] public float jingleVolume = 0.8f;
    [Range(0f, 1f)] public float uiVolume = 0.5f;

    private AudioSource source;
    private AudioSource bgmSource;
    private AudioClip genCoin, genDamage, genKey, genBgm;
    private AudioClip genJump, genSlamStart, genSlamLand, genDash, genImpulse, genHit;
    private AudioClip genBossIntro, genBossWarning, genBossShoot, genBossHit, genExplosion, genWin, genLose, genClick;
    private AudioClip[] genSplat;
    private readonly System.Collections.Generic.Dictionary<AudioClip, float> lastPlayed = new System.Collections.Generic.Dictionary<AudioClip, float>();

    // Typing blip for dialogue / intro text. Static so it works in scenes that have no AudioManager (Intro, menus).
    private static AudioClip blipClip;
    public static AudioClip BlipClip { get { return blipClip != null ? blipClip : (blipClip = BuildBlip()); } }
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
        bool paused = gm != null && (gm.isPaused || gm.isEndGame);   // music steps back for pause and the win / lose jingle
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

    // ---------- gameplay sounds ----------
    public void PlayJump()      { Play(Pick(jumpClip, ref genJump, BuildJump), jumpVolume, 0.05f); }
    public void PlaySlamStart() { Play(Pick(slamStartClip, ref genSlamStart, BuildSlamStart), slamVolume * 0.7f); }
    public void PlaySlamLand()  { Play(Pick(slamLandClip, ref genSlamLand, BuildSlamLand), slamVolume); }
    public void PlayGrapple(bool dash)
    {
        if (dash) Play(Pick(dashClip, ref genDash, BuildDash), grappleVolume);
        else      Play(Pick(impulseClip, ref genImpulse, BuildImpulse), grappleVolume);
    }
    public void PlayHit()       { Play(Pick(hitClip, ref genHit, BuildHit), hitVolume, 0.04f); }

    // enemy killed: wet splat, a random one of 3 variants so kills do not sound identical
    public void PlaySplat()
    {
        AudioClip clip;
        if (splatClips != null && splatClips.Length > 0) clip = splatClips[Random.Range(0, splatClips.Length)];
        else
        {
            if (genSplat == null) genSplat = new[] { BuildSplat(101), BuildSplat(202), BuildSplat(303) };
            clip = genSplat[Random.Range(0, genSplat.Length)];
        }
        Play(clip, splatVolume, 0.04f);
    }

    // ---------- boss ----------
    public void PlayBossIntro()   { Play(Pick(bossIntroClip, ref genBossIntro, BuildBossIntro), bossVolume); }
    public void PlayBossWarning() { Play(Pick(bossWarningClip, ref genBossWarning, BuildBossWarning), bossVolume * 0.8f); }
    public void PlayBossShoot()   { Play(Pick(bossShootClip, ref genBossShoot, BuildBossShoot), bossVolume * 0.5f, 0.06f); }
    public void PlayBossHit()     { Play(Pick(bossHitClip, ref genBossHit, BuildBossHit), bossVolume); }
    public void PlayExplosion()   { Play(Pick(explosionClip, ref genExplosion, BuildExplosion), bossVolume); }

    // ---------- game flow / UI ----------
    public void PlayWin()   { Play(Pick(winClip, ref genWin, BuildWin), jingleVolume); }
    public void PlayLose()  { Play(Pick(loseClip, ref genLose, BuildLose), jingleVolume); }
    public void PlayClick() { Play(Pick(clickClip, ref genClick, BuildClick), uiVolume); }

    private static AudioClip Pick(AudioClip custom, ref AudioClip generated, System.Func<AudioClip> build)
    {
        return custom != null ? custom : (generated != null ? generated : (generated = build()));
    }

    // minGap = ignore the sound if the same clip played less than this many seconds ago (stops machine-gun stacking)
    private void Play(AudioClip clip, float volume, float minGap)
    {
        if (clip == null) return;
        float now = Time.unscaledTime;
        float last;
        if (minGap > 0f && lastPlayed.TryGetValue(clip, out last) && now - last < minGap) return;
        lastPlayed[clip] = now;
        Play(clip, volume);
    }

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

    // ---------- generated sound effects ----------
    private static AudioClip BuildJump()      // soft upward "boip"
    {
        var d = new float[(int)(0.16f * Rate)];
        AddSweep(d, 0f, 0.16f, 260f, 560f, 0.5f, 9f, 0.2f);
        return ToClip("sfx_jump", d);
    }

    private static AudioClip BuildSlamStart() // falling whoosh
    {
        var d = new float[(int)(0.28f * Rate)];
        AddNoise(d, 0f, 0.28f, 0.5f, 6f, 0.08f, 7, 0.5f);
        AddSweep(d, 0f, 0.28f, 700f, 160f, 0.25f, 6f, 0f);
        return ToClip("sfx_slam_start", d);
    }

    private static AudioClip BuildSlamLand()  // heavy thud + crack
    {
        var d = new float[(int)(0.5f * Rate)];
        AddSweep(d, 0f, 0.45f, 120f, 38f, 0.9f, 6f, 0.3f);
        AddNoise(d, 0f, 0.25f, 0.7f, 14f, 0.25f, 3, -1f);
        AddNoise(d, 0f, 0.05f, 0.5f, 40f, 0.7f, 5, -1f);
        return ToClip("sfx_slam_land", d);
    }

    private static AudioClip BuildDash()      // red grapple: fast rising zip
    {
        var d = new float[(int)(0.3f * Rate)];
        AddNoise(d, 0f, 0.3f, 0.45f, 5f, 0.6f, 11, 0.05f);
        AddSweep(d, 0f, 0.22f, 320f, 1500f, 0.3f, 8f, 0.4f);
        return ToClip("sfx_dash", d);
    }

    private static AudioClip BuildImpulse()   // green grapple: springy "boing"
    {
        var d = new float[(int)(0.42f * Rate)];
        AddSweep(d, 0f, 0.18f, 200f, 700f, 0.5f, 6f, 0.3f);
        AddSweep(d, 0.12f, 0.28f, 700f, 300f, 0.35f, 7f, 0.3f);
        return ToClip("sfx_impulse", d);
    }

    private static AudioClip BuildHit()       // enemy hurt but alive: short thwack
    {
        var d = new float[(int)(0.12f * Rate)];
        AddNoise(d, 0f, 0.1f, 0.6f, 30f, 0.6f, 21, -1f);
        AddSweep(d, 0f, 0.1f, 260f, 110f, 0.6f, 25f, 0.2f);
        return ToClip("sfx_hit", d);
    }

    private static AudioClip BuildSplat(int seed) // gore: wet squelch with a couple of pops
    {
        var d = new float[(int)(0.42f * Rate)];
        var rng = new System.Random(seed);
        float lo = 0.09f + (float)rng.NextDouble() * 0.06f;
        AddNoise(d, 0f, 0.18f, 0.9f, 12f, lo, seed, -1f);
        AddNoise(d, 0.06f, 0.30f, 0.6f, 8f, lo * 0.6f, seed + 1, -1f);
        AddSweep(d, 0f, 0.3f, 220f + seed % 40, 70f, 0.5f, 10f, 0.3f);
        AddSweep(d, 0.12f, 0.05f, 500f, 200f, 0.3f, 40f, 0f);
        AddSweep(d, 0.20f, 0.05f, 420f, 150f, 0.25f, 40f, 0f);
        return ToClip("sfx_splat" + seed, d);
    }

    private static AudioClip BuildBossIntro() // low "BWAAM" sting
    {
        var d = new float[(int)(1.8f * Rate)];
        AddTone(d, 0f, 1.8f, 55f, 0.5f, 1.4f, 0.6f, 0.3f);
        AddTone(d, 0f, 1.8f, 58.3f, 0.45f, 1.4f, 0.6f, 0.3f);   // slightly off = unsettling beating
        AddSweep(d, 0f, 0.5f, 300f, 60f, 0.5f, 5f, 0.5f);
        AddNoise(d, 0f, 1.0f, 0.4f, 2.5f, 0.1f, 61, -1f);
        return ToClip("sfx_boss_intro", d);
    }

    private static AudioClip BuildBossWarning() // two dissonant alarm beeps = "attack is coming"
    {
        var d = new float[(int)(0.55f * Rate)];
        for (int i = 0; i < 2; i++)
        {
            AddTone(d, i * 0.27f, 0.22f, 466.16f, 0.3f, 3f, 0.5f, 0.3f);
            AddTone(d, i * 0.27f, 0.22f, 493.88f, 0.3f, 3f, 0.5f, 0.3f);
        }
        return ToClip("sfx_boss_warning", d);
    }

    private static AudioClip BuildBossShoot() // energy zap
    {
        var d = new float[(int)(0.14f * Rate)];
        AddSweep(d, 0f, 0.14f, 1100f, 260f, 0.45f, 14f, 0.5f);
        AddNoise(d, 0f, 0.03f, 0.2f, 60f, 0.6f, 31, -1f);
        return ToClip("sfx_boss_shoot", d);
    }

    private static AudioClip BuildBossHit()   // heavy meaty thump + metal ring
    {
        var d = new float[(int)(0.3f * Rate)];
        AddSweep(d, 0f, 0.28f, 170f, 60f, 0.8f, 9f, 0.4f);
        AddNoise(d, 0f, 0.12f, 0.6f, 20f, 0.4f, 41, -1f);
        AddTone(d, 0f, 0.25f, 880f, 0.15f, 18f, 0.3f, 0f);
        return ToClip("sfx_boss_hit", d);
    }

    private static AudioClip BuildExplosion() // boss hand destroyed
    {
        var d = new float[(int)(1.0f * Rate)];
        AddNoise(d, 0f, 0.95f, 0.9f, 3.5f, 0.04f, 51, 0.5f);
        AddSweep(d, 0f, 0.8f, 90f, 28f, 1f, 3.5f, 0.3f);
        return ToClip("sfx_explosion", d);
    }

    private static AudioClip BuildWin()       // rising major arpeggio
    {
        var d = new float[(int)(1.5f * Rate)];
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < notes.Length; i++)
            AddTone(d, i * 0.12f, i == 3 ? 1.0f : 0.5f, notes[i], 0.35f, 3f, 0.3f, 0.1f);
        return ToClip("sfx_win", d);
    }

    private static AudioClip BuildLose()      // slow falling minor line
    {
        var d = new float[(int)(2.0f * Rate)];
        float[] notes = { 329.63f, 261.63f, 220.00f, 164.81f };
        for (int i = 0; i < notes.Length; i++)
            AddTone(d, i * 0.35f, i == 3 ? 1.0f : 0.45f, notes[i], 0.35f, i == 3 ? 2.5f : 4f, 0.4f, 0.15f);
        return ToClip("sfx_lose", d);
    }

    private static AudioClip BuildClick()
    {
        var d = new float[(int)(0.05f * Rate)];
        AddTone(d, 0f, 0.05f, 880f, 0.35f, 40f, 0.2f, 0f);
        return ToClip("sfx_click", d);
    }

    private static AudioClip BuildBlip()      // one letter of typed dialogue (pitch is set by the player of the sound)
    {
        var d = new float[(int)(0.035f * Rate)];
        AddTone(d, 0f, 0.035f, 620f, 0.35f, 30f, 0.4f, 0f);
        return ToClip("sfx_blip", d);
    }

    // sine that glides from f0 to f1 over len seconds
    private static void AddSweep(float[] d, float start, float len, float f0, float f1, float vol,
        float decay, float h2)
    {
        int s = (int)(start * Rate);
        int n = (int)(len * Rate);
        float twoPi = Mathf.PI * 2f;
        float phase = 0f;
        for (int i = 0; i < n && s + i < d.Length; i++)
        {
            float t = i / (float)Rate;
            phase += Mathf.Lerp(f0, f1, t / len) / Rate;
            float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, t / 0.003f) * Mathf.Min(1f, (len - t) / 0.01f);
            d[s + i] += vol * env * (Mathf.Sin(twoPi * phase) + h2 * Mathf.Sin(twoPi * phase * 2f));
        }
    }

    // low-passed noise. lp = filter amount (small = dark / muffled). fromLp >= 0 = glide the filter from fromLp to lp.
    private static void AddNoise(float[] d, float start, float len, float vol, float decay,
        float lp, int seed, float fromLp)
    {
        var rng = new System.Random(seed);
        int s = (int)(start * Rate);
        int n = (int)(len * Rate);
        float y = 0f;
        for (int i = 0; i < n && s + i < d.Length; i++)
        {
            float t = i / (float)Rate;
            float c = fromLp < 0f ? lp : Mathf.Lerp(fromLp, lp, t / len);
            c = Mathf.Clamp(c, 0.01f, 1f);
            float raw = (float)(rng.NextDouble() * 2.0 - 1.0);
            y += (raw - y) * c;
            float gain = 0.58f / Mathf.Sqrt(c / (2f - c));   // keeps dark noise as loud as bright noise
            float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, t / 0.002f) * Mathf.Min(1f, (len - t) / 0.01f);
            d[s + i] += vol * env * y * gain;
        }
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
