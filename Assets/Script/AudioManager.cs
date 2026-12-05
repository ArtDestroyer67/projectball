using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    [System.Serializable]
    public class SceneBgmEntry
    {
        public string sceneName;
        public AudioClip clip;
    }

    public static AudioManager instance;

    [Header("Clips (ว่างไว้ = ใช้เสียงที่สร้างอัตโนมัติ)")]
    public AudioClip coinClip;
    public AudioClip damageClip;
    public AudioClip keyClip;
    [Tooltip("Music of the scene this AudioManager is placed in (empty = a generated theme)")]
    public AudioClip bgmClip;

    [Header("Per-scene BGM (scene name -> music)")]
    [Tooltip("Optional: pick the music of any scene from one place. Overrides the generated themes")]
    public SceneBgmEntry[] sceneBgm;

    [Header("More sounds (empty = generated automatically, or drop your own file in)")]
    [Tooltip("Player")] public AudioClip jumpClip, slamStartClip, slamLandClip, dashClip, impulseClip;
    [Tooltip("Enemies / gore")] public AudioClip hitClip;
    public AudioClip[] splatClips;
    [Tooltip("Boss")] public AudioClip bossIntroClip, bossWarningClip, bossShootClip, bossHitClip, explosionClip;
    [Tooltip("Game flow / UI")] public AudioClip winClip, loseClip, clickClip;

    [Header("Background Music")]
    public bool playBgmOnStart = true;
    [Range(0f, 1f)] public float bgmVolume = 0.25f;
    [Range(0f, 1f)] public float bgmVolumeWhenPaused = 0.08f;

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

    private readonly Dictionary<string, AudioClip> sceneClips = new Dictionary<string, AudioClip>();
    private readonly Dictionary<string, AudioClip> genThemes = new Dictionary<string, AudioClip>();
    private bool autoCreated;
    private bool retired;
    private static bool creatingAuto;

    private static AudioClip blipClip;
    public static AudioClip BlipClip { get { return blipClip != null ? blipClip : (blipClip = BuildBlip()); } }
    private const int Rate = 44100;

    public static AudioManager Instance
    {
        get
        {
            if (instance == null) instance = FindFirstObjectByType<AudioManager>();
            if (instance == null)
            {
                creatingAuto = true;
                try { instance = new GameObject("AudioManager").AddComponent<AudioManager>(); }
                finally { creatingAuto = false; }
            }
            return instance;
        }
    }

    private void Awake()
    {
        string home = gameObject.scene.name;

        if (instance != null && instance != this)
        {
            if (instance.autoCreated)
            {

                instance.Retire();
            }
            else
            {

                instance.RegisterSceneClips(this, home);
                Destroy(gameObject);
                return;
            }
        }
        autoCreated = creatingAuto;
        instance = this;
        RegisterSceneClips(this, home);
        DontDestroyOnLoad(gameObject);
        SetupSource();
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void Start()
    {
        if (playBgmOnStart) PlayBgm();
    }

    private void Retire()
    {
        retired = true;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
        Destroy(gameObject);
    }

    private void RegisterSceneClips(AudioManager from, string home)
    {
        if (from.bgmClip != null && !string.IsNullOrEmpty(home)) sceneClips[home] = from.bgmClip;
        if (from.sceneBgm == null) return;
        foreach (var e in from.sceneBgm)
            if (e != null && !string.IsNullOrEmpty(e.sceneName) && e.clip != null) sceneClips[e.sceneName] = e.clip;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (retired || mode != LoadSceneMode.Single) return;
        if (playBgmOnStart) PlayBgmForScene(scene.name);
    }

    private void Update()
    {
        if (bgmSource == null) return;
        var gm = Gamemanager.instance;
        bool paused = gm != null && (gm.isPaused || gm.isEndGame);
        float target = (paused ? bgmVolumeWhenPaused : bgmVolume) * masterVolume * GameSettings.Master * GameSettings.Music;
        bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, target, 2f * Time.unscaledDeltaTime);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    private void SetupSource()
    {
        if (source != null) return;
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        bgmSource.volume = bgmVolume * masterVolume;
    }

    public void PlayBgm()
    {
        PlayBgmForScene(SceneManager.GetActiveScene().name);
    }

    public void PlayBgmForScene(string sceneName)
    {
        SetupSource();

        var intro = FindFirstObjectByType<IntroCutscene>();
        if (intro != null && intro.music != null) { StopBgm(); return; }

        var clip = ClipForScene(sceneName);
        if (clip == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;
        bgmSource.clip = clip;
        bgmSource.volume = 0f;
        bgmSource.Play();
    }

    private AudioClip ClipForScene(string sceneName)
    {
        AudioClip clip;
        if (!string.IsNullOrEmpty(sceneName) && sceneClips.TryGetValue(sceneName, out clip) && clip != null) return clip;
        return GetTheme(ThemeKey(sceneName));
    }

    private static string ThemeKey(string sceneName)
    {
        if (sceneName == "MainMenu" || sceneName == MainMenu.MenuSceneName("")) return "menu";
        if (FindFirstObjectByType<BossController>() != null) return "boss";
        return "default";
    }

    private AudioClip GetTheme(string key)
    {
        AudioClip clip;
        if (genThemes.TryGetValue(key, out clip) && clip != null) return clip;
        switch (key)
        {
            case "menu":   clip = BuildTheme("bgm_menu", MenuTheme()); break;
            case "select": clip = BuildTheme("bgm_select", SelectTheme()); break;
            case "boss":   clip = BuildTheme("bgm_boss", BossTheme()); break;
            default:       clip = genBgm ??= BuildBgm(); break;
        }
        genThemes[key] = clip;
        return clip;
    }

    public void StopBgm()
    {
        if (bgmSource != null) bgmSource.Stop();
    }

    public void StopAll()
    {
        if (source != null) source.Stop();
        StopBgm();
    }

    public void PreviewBgm(AudioClip clip)
    {
        if (clip == null) return;
        SetupSource();
        bgmSource.clip = clip;
        bgmSource.volume = 0f;
        bgmSource.Play();
    }

    public void PlayCoin()   { Play(coinClip   != null ? coinClip   : (genCoin   ??= BuildCoin()),   coinVolume); }
    public void PlayDamage() { Play(damageClip != null ? damageClip : (genDamage ??= BuildDamage()), damageVolume); }
    public void PlayKey()    { Play(keyClip    != null ? keyClip    : (genKey    ??= BuildKey()),    keyVolume); }

    public void PlayJump()      { Play(Pick(jumpClip, ref genJump, BuildJump), jumpVolume, 0.05f); }
    public void PlaySlamStart() { Play(Pick(slamStartClip, ref genSlamStart, BuildSlamStart), slamVolume * 0.7f); }
    public void PlaySlamLand()  { Play(Pick(slamLandClip, ref genSlamLand, BuildSlamLand), slamVolume); }
    public void PlayGrapple(bool dash)
    {
        if (dash) Play(Pick(dashClip, ref genDash, BuildDash), grappleVolume);
        else      Play(Pick(impulseClip, ref genImpulse, BuildImpulse), grappleVolume);
    }
    public void PlayHit()       { Play(Pick(hitClip, ref genHit, BuildHit), hitVolume, 0.04f); }

    public void PlaySplat()
    {
        AudioClip clip;
        if (splatClips != null && splatClips.Length > 0) clip = splatClips[Random.Range(0, splatClips.Length)];
        else
        {
            var gen = GeneratedSplats();
            clip = gen[Random.Range(0, gen.Length)];
        }
        Play(clip, splatVolume, 0.04f);
    }

    private AudioClip[] GeneratedSplats()
    {
        return genSplat ??= new[] { BuildSplat(101), BuildSplat(202), BuildSplat(303) };
    }

    public void PlayBossIntro()   { Play(Pick(bossIntroClip, ref genBossIntro, BuildBossIntro), bossVolume); }
    public void PlayBossWarning() { Play(Pick(bossWarningClip, ref genBossWarning, BuildBossWarning), bossVolume * 0.8f); }
    public void PlayBossShoot()   { Play(Pick(bossShootClip, ref genBossShoot, BuildBossShoot), bossVolume * 0.5f, 0.06f); }
    public void PlayBossHit()     { Play(Pick(bossHitClip, ref genBossHit, BuildBossHit), bossVolume); }
    public void PlayExplosion()   { Play(Pick(explosionClip, ref genExplosion, BuildExplosion), bossVolume); }

    public void PlayWin()   { Play(Pick(winClip, ref genWin, BuildWin), jingleVolume); }
    public void PlayLose()  { Play(Pick(loseClip, ref genLose, BuildLose), jingleVolume); }
    public void PlayClick() { Play(Pick(clickClip, ref genClick, BuildClick), uiVolume); }

    public class SoundEntry
    {
        public string group;
        public string name;
        public AudioClip clip;
        public bool custom;
        public System.Action play;
    }

    // Every sound the game can make, in one place. SoundTester reads this list,
    // so when you add a new sound to the game, add it here too.
    public List<SoundEntry> GetAllSounds()
    {
        var list = new List<SoundEntry>();
        void Add(string group, string name, bool custom, AudioClip clip, System.Action play)
        {
            list.Add(new SoundEntry { group = group, name = name, custom = custom, clip = clip, play = play });
        }

        Add("PLAYER", "coin", coinClip != null, coinClip != null ? coinClip : (genCoin ??= BuildCoin()), PlayCoin);
        Add("PLAYER", "damage", damageClip != null, damageClip != null ? damageClip : (genDamage ??= BuildDamage()), PlayDamage);
        Add("PLAYER", "key", keyClip != null, keyClip != null ? keyClip : (genKey ??= BuildKey()), PlayKey);
        Add("PLAYER", "jump", jumpClip != null, Pick(jumpClip, ref genJump, BuildJump), PlayJump);
        Add("PLAYER", "slam start", slamStartClip != null, Pick(slamStartClip, ref genSlamStart, BuildSlamStart), PlaySlamStart);
        Add("PLAYER", "slam land", slamLandClip != null, Pick(slamLandClip, ref genSlamLand, BuildSlamLand), PlaySlamLand);
        Add("PLAYER", "dash", dashClip != null, Pick(dashClip, ref genDash, BuildDash), () => PlayGrapple(true));
        Add("PLAYER", "impulse", impulseClip != null, Pick(impulseClip, ref genImpulse, BuildImpulse), () => PlayGrapple(false));

        Add("ENEMY / GORE", "hit", hitClip != null, Pick(hitClip, ref genHit, BuildHit), PlayHit);
        if (splatClips != null && splatClips.Length > 0)
        {
            for (int i = 0; i < splatClips.Length; i++)
            {
                var c = splatClips[i];
                if (c == null) continue;
                Add("ENEMY / GORE", "splat " + (i + 1), true, c, () => Play(c, splatVolume));
            }
        }
        else
        {
            var gen = GeneratedSplats();
            for (int i = 0; i < gen.Length; i++)
            {
                var c = gen[i];
                Add("ENEMY / GORE", "splat " + (i + 1), false, c, () => Play(c, splatVolume));
            }
        }

        Add("BOSS", "boss intro", bossIntroClip != null, Pick(bossIntroClip, ref genBossIntro, BuildBossIntro), PlayBossIntro);
        Add("BOSS", "boss warning", bossWarningClip != null, Pick(bossWarningClip, ref genBossWarning, BuildBossWarning), PlayBossWarning);
        Add("BOSS", "boss shoot", bossShootClip != null, Pick(bossShootClip, ref genBossShoot, BuildBossShoot), PlayBossShoot);
        Add("BOSS", "boss hit", bossHitClip != null, Pick(bossHitClip, ref genBossHit, BuildBossHit), PlayBossHit);
        Add("BOSS", "explosion", explosionClip != null, Pick(explosionClip, ref genExplosion, BuildExplosion), PlayExplosion);

        Add("GAME FLOW / UI", "win", winClip != null, Pick(winClip, ref genWin, BuildWin), PlayWin);
        Add("GAME FLOW / UI", "lose", loseClip != null, Pick(loseClip, ref genLose, BuildLose), PlayLose);
        Add("GAME FLOW / UI", "click", clickClip != null, Pick(clickClip, ref genClick, BuildClick), PlayClick);
        Add("GAME FLOW / UI", "typing blip", false, BlipClip, () => Play(BlipClip, 0.35f));

        foreach (var key in new[] { "default", "menu", "boss" })
        {
            var c = GetTheme(key);
            Add("MUSIC", "bgm " + key + " (generated theme)", false, c, () => PreviewBgm(c));
        }
        foreach (var kv in sceneClips)
        {
            var c = kv.Value;
            if (c == null) continue;
            Add("MUSIC", "bgm scene: " + kv.Key, true, c, () => PreviewBgm(c));
        }
        return list;
    }

    private static AudioClip Pick(AudioClip custom, ref AudioClip generated, System.Func<AudioClip> build)
    {
        return custom != null ? custom : (generated != null ? generated : (generated = build()));
    }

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
        source.PlayOneShot(clip, volume * masterVolume * GameSettings.Master * GameSettings.Sfx);
    }

    private static AudioClip BuildBgm()
    {
        const float bar = 2f;
        var d = new float[(int)(16f * Rate)];

        float[] bass = { 130.81f, 110.00f, 87.31f, 98.00f };
        float[][] chord =
        {
            new[] { 261.63f, 329.63f, 392.00f, 523.25f },
            new[] { 220.00f, 261.63f, 329.63f, 440.00f },
            new[] { 349.23f, 440.00f, 523.25f, 440.00f },
            new[] { 392.00f, 493.88f, 587.33f, 493.88f },
        };
        int[] arp = { 0, 1, 2, 3, 2, 1, 2, 1 };
        float[] pent = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f };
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

            AddTone(d, t0,        0.9f, bass[c], 0.32f, 2.5f, 0.25f, 0.05f);
            AddTone(d, t0 + 1.0f, 0.9f, bass[c], 0.28f, 2.5f, 0.25f, 0.05f);

            for (int i = 0; i < 8; i++)
                AddTone(d, t0 + i * 0.25f, 0.25f, chord[c][arp[i]], 0.10f, 6f, 0.30f, 0.10f);

            for (int i = 0; i < 4; i++)
            {
                int n = melody[b][i];
                if (n < 0) continue;
                AddTone(d, t0 + i * 0.5f, 0.48f, pent[n], 0.15f, 3.5f, 0.15f, 0f);
            }
        }
        return ToClip("bgm_loop", d);
    }

    private class Theme
    {
        public float bpm = 120f;
        public int root = 60;
        public int[] chordRoots = { 0, 0, 0, 0 };
        public string quality = "MMMM";
        public int[] scale = { 0, 2, 4, 7, 9 };
        public int[][] melody;
        public int[] arp = { 0, 1, 2, 3, 2, 1, 2, 1 };
        public float h2 = 0.2f, h3 = 0.1f;
        public float bassVol = 0.30f, arpVol = 0.10f, leadVol = 0.15f;
        public bool drums;
        public int seed = 1;
    }

    private static Theme MenuTheme()
    {
        return new Theme
        {
            bpm = 84f, root = 57, chordRoots = new[] { 0, -4, 3, -2 }, quality = "mMMM",
            scale = new[] { 0, 3, 5, 7, 10 },
            melody = new[]
            {
                new[] { 2, -1, 3, -1 }, new[] { 4, -1, 3, 2 },
                new[] { 3, -1, 2, -1 }, new[] { 1, -1, 0, -1 },
                new[] { 2, -1, 3, -1 }, new[] { 5, -1, 4, 3 },
                new[] { 2, -1, 1, -1 }, new[] { 0, -1, -1, -1 },
            },
            h2 = 0.15f, h3 = 0.10f, bassVol = 0.30f, arpVol = 0.08f, leadVol = 0.15f, seed = 11
        };
    }

    private static Theme SelectTheme()
    {
        return new Theme
        {
            bpm = 112f, root = 62, chordRoots = new[] { 0, 7, 9, 5 }, quality = "MMmM",
            scale = new[] { 0, 2, 4, 7, 9 },
            melody = new[]
            {
                new[] { 2, 3, 4, 3 }, new[] { 4, 5, 4, 2 },
                new[] { 2, 3, 2, 0 }, new[] { 1, 2, -1, 2 },
                new[] { 3, 4, 5, 4 }, new[] { 6, 5, 4, 3 },
                new[] { 2, 3, 2, 1 }, new[] { 2, -1, 0, -1 },
            },
            h2 = 0.30f, h3 = 0.15f, bassVol = 0.30f, arpVol = 0.11f, leadVol = 0.16f, seed = 22
        };
    }

    private static Theme BossTheme()
    {
        return new Theme
        {
            bpm = 148f, root = 52, chordRoots = new[] { 0, -4, -2, -5 }, quality = "mMMd",
            scale = new[] { 0, 3, 5, 6, 7, 10 },
            melody = new[]
            {
                new[] { 3, 3, 4, 3 }, new[] { 5, 4, 3, 2 },
                new[] { 2, 2, 3, 2 }, new[] { 4, 3, 2, 1 },
                new[] { 3, 3, 4, 5 }, new[] { 6, 5, 4, 3 },
                new[] { 2, 3, 2, 0 }, new[] { 1, 0, -1, 0 },
            },
            arp = new[] { 0, 2, 1, 3, 0, 2, 1, 3 },
            h2 = 0.50f, h3 = 0.35f, bassVol = 0.38f, arpVol = 0.09f, leadVol = 0.14f, drums = true, seed = 33
        };
    }

    private static float Mtof(float midi) { return 440f * Mathf.Pow(2f, (midi - 69f) / 12f); }

    private static int[] Triad(char q)
    {
        if (q == 'm') return new[] { 0, 3, 7 };
        if (q == 'd') return new[] { 0, 3, 6 };
        return new[] { 0, 4, 7 };
    }

    private static AudioClip BuildTheme(string clipName, Theme th)
    {
        float beat = 60f / th.bpm;
        float bar = beat * 4f;
        var d = new float[(int)(8f * bar * Rate)];

        for (int b = 0; b < 8; b++)
        {
            float t0 = b * bar;
            int c = b / 2;
            int off = ((th.chordRoots[c] % 12) + 12) % 12;
            if (off > 6) off -= 12;
            int rootMidi = th.root + off;
            int[] tri = Triad(th.quality[c]);
            int[] notes = { rootMidi + tri[0], rootMidi + tri[1], rootMidi + tri[2], rootMidi + 12 };

            float bassF = Mtof(rootMidi - 12);
            if (th.drums)
            {
                for (int i = 0; i < 8; i++)
                    AddTone(d, t0 + i * beat * 0.5f, beat * 0.5f, bassF, th.bassVol, 5f, 0.35f, 0.15f);
            }
            else
            {
                AddTone(d, t0,            beat * 1.8f, bassF, th.bassVol, 2.5f, 0.25f, 0.05f);
                AddTone(d, t0 + beat * 2f, beat * 1.8f, bassF, th.bassVol * 0.9f, 2.5f, 0.25f, 0.05f);
            }

            for (int i = 0; i < 8; i++)
                AddTone(d, t0 + i * beat * 0.5f, beat * 0.5f, Mtof(notes[th.arp[i % th.arp.Length]]),
                    th.arpVol, 6f, 0.30f, 0.10f);

            for (int i = 0; i < 4; i++)
            {
                int n = th.melody[b][i];
                if (n < 0) continue;
                int midi = th.root + 12 + th.scale[n % th.scale.Length] + 12 * (n / th.scale.Length);
                AddTone(d, t0 + i * beat, beat * 0.96f, Mtof(midi), th.leadVol, 3.5f, th.h2, th.h3 * 0.5f);
            }

            if (th.drums)
            {
                for (int k = 0; k < 4; k++)
                {
                    float tb = t0 + k * beat;
                    if (k % 2 == 0) AddSweep(d, tb, 0.18f, 130f, 45f, 0.75f, 14f, 0.2f);
                    else AddNoise(d, tb, 0.14f, 0.32f, 22f, 0.5f, th.seed + b * 4 + k, -1f);
                    AddNoise(d, tb + beat * 0.5f, 0.04f, 0.10f, 60f, 0.9f, th.seed + 100 + b * 4 + k, -1f);
                }
            }
        }
        return ToClip(clipName, d);
    }

    private static AudioClip BuildCoin()
    {
        var d = new float[(int)(0.34f * Rate)];
        AddTone(d, 0.00f, 0.09f, 987.77f, 0.6f, 4f, 0.30f, 0.10f);
        AddTone(d, 0.08f, 0.26f, 1318.51f, 0.6f, 11f, 0.30f, 0.10f);
        return ToClip("sfx_coin", d);
    }

    private static AudioClip BuildKey()
    {
        var d = new float[(int)(0.70f * Rate)];
        float[] notes = { 1046.5f, 1318.5f, 1568.0f, 2093.0f };
        for (int i = 0; i < notes.Length; i++)
            AddTone(d, i * 0.085f, 0.36f, notes[i], 0.38f, 7f, 0.45f, 0.20f);
        return ToClip("sfx_key", d);
    }

    private static AudioClip BuildDamage()
    {
        float dur = 0.34f;
        var d = new float[(int)(dur * Rate)];
        var rng = new System.Random(1234);
        float phase = 0f, lp = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)Rate;
            float freq = Mathf.Lerp(240f, 60f, t / dur);
            phase += freq / Rate;
            float saw = 2f * (phase - Mathf.Floor(phase)) - 1f;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            float raw = saw * 0.6f + noise * 0.5f * Mathf.Exp(-t * 14f);
            lp += (raw - lp) * 0.35f;
            float env = Mathf.Exp(-t * 8f) * Mathf.Min(1f, t / 0.002f) * Mathf.Min(1f, (dur - t) / 0.02f);
            d[i] = lp * env;
        }
        return ToClip("sfx_damage", d);
    }

    private static AudioClip BuildJump()
    {
        var d = new float[(int)(0.16f * Rate)];
        AddSweep(d, 0f, 0.16f, 260f, 560f, 0.5f, 9f, 0.2f);
        return ToClip("sfx_jump", d);
    }

    private static AudioClip BuildSlamStart()
    {
        var d = new float[(int)(0.28f * Rate)];
        AddNoise(d, 0f, 0.28f, 0.5f, 6f, 0.08f, 7, 0.5f);
        AddSweep(d, 0f, 0.28f, 700f, 160f, 0.25f, 6f, 0f);
        return ToClip("sfx_slam_start", d);
    }

    private static AudioClip BuildSlamLand()
    {
        var d = new float[(int)(0.5f * Rate)];
        AddSweep(d, 0f, 0.45f, 120f, 38f, 0.9f, 6f, 0.3f);
        AddNoise(d, 0f, 0.25f, 0.7f, 14f, 0.25f, 3, -1f);
        AddNoise(d, 0f, 0.05f, 0.5f, 40f, 0.7f, 5, -1f);
        return ToClip("sfx_slam_land", d);
    }

    private static AudioClip BuildDash()
    {
        var d = new float[(int)(0.3f * Rate)];
        AddNoise(d, 0f, 0.3f, 0.45f, 5f, 0.6f, 11, 0.05f);
        AddSweep(d, 0f, 0.22f, 320f, 1500f, 0.3f, 8f, 0.4f);
        return ToClip("sfx_dash", d);
    }

    private static AudioClip BuildImpulse()
    {
        var d = new float[(int)(0.42f * Rate)];
        AddSweep(d, 0f, 0.18f, 200f, 700f, 0.5f, 6f, 0.3f);
        AddSweep(d, 0.12f, 0.28f, 700f, 300f, 0.35f, 7f, 0.3f);
        return ToClip("sfx_impulse", d);
    }

    private static AudioClip BuildHit()
    {
        var d = new float[(int)(0.12f * Rate)];
        AddNoise(d, 0f, 0.1f, 0.6f, 30f, 0.6f, 21, -1f);
        AddSweep(d, 0f, 0.1f, 260f, 110f, 0.6f, 25f, 0.2f);
        return ToClip("sfx_hit", d);
    }

    private static AudioClip BuildSplat(int seed)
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

    private static AudioClip BuildBossIntro()
    {
        var d = new float[(int)(1.8f * Rate)];
        AddTone(d, 0f, 1.8f, 55f, 0.5f, 1.4f, 0.6f, 0.3f);
        AddTone(d, 0f, 1.8f, 58.3f, 0.45f, 1.4f, 0.6f, 0.3f);
        AddSweep(d, 0f, 0.5f, 300f, 60f, 0.5f, 5f, 0.5f);
        AddNoise(d, 0f, 1.0f, 0.4f, 2.5f, 0.1f, 61, -1f);
        return ToClip("sfx_boss_intro", d);
    }

    private static AudioClip BuildBossWarning()
    {
        var d = new float[(int)(0.55f * Rate)];
        for (int i = 0; i < 2; i++)
        {
            AddTone(d, i * 0.27f, 0.22f, 466.16f, 0.3f, 3f, 0.5f, 0.3f);
            AddTone(d, i * 0.27f, 0.22f, 493.88f, 0.3f, 3f, 0.5f, 0.3f);
        }
        return ToClip("sfx_boss_warning", d);
    }

    private static AudioClip BuildBossShoot()
    {
        var d = new float[(int)(0.14f * Rate)];
        AddSweep(d, 0f, 0.14f, 1100f, 260f, 0.45f, 14f, 0.5f);
        AddNoise(d, 0f, 0.03f, 0.2f, 60f, 0.6f, 31, -1f);
        return ToClip("sfx_boss_shoot", d);
    }

    private static AudioClip BuildBossHit()
    {
        var d = new float[(int)(0.3f * Rate)];
        AddSweep(d, 0f, 0.28f, 170f, 60f, 0.8f, 9f, 0.4f);
        AddNoise(d, 0f, 0.12f, 0.6f, 20f, 0.4f, 41, -1f);
        AddTone(d, 0f, 0.25f, 880f, 0.15f, 18f, 0.3f, 0f);
        return ToClip("sfx_boss_hit", d);
    }

    private static AudioClip BuildExplosion()
    {
        var d = new float[(int)(1.0f * Rate)];
        AddNoise(d, 0f, 0.95f, 0.9f, 3.5f, 0.04f, 51, 0.5f);
        AddSweep(d, 0f, 0.8f, 90f, 28f, 1f, 3.5f, 0.3f);
        return ToClip("sfx_explosion", d);
    }

    private static AudioClip BuildWin()
    {
        var d = new float[(int)(1.5f * Rate)];
        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < notes.Length; i++)
            AddTone(d, i * 0.12f, i == 3 ? 1.0f : 0.5f, notes[i], 0.35f, 3f, 0.3f, 0.1f);
        return ToClip("sfx_win", d);
    }

    private static AudioClip BuildLose()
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

    private static AudioClip BuildBlip()
    {
        var d = new float[(int)(0.035f * Rate)];
        AddTone(d, 0f, 0.035f, 620f, 0.35f, 30f, 0.4f, 0f);
        return ToClip("sfx_blip", d);
    }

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
            float gain = 0.58f / Mathf.Sqrt(c / (2f - c));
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
                        * Mathf.Min(1f, t / 0.003f)
                        * Mathf.Min(1f, (len - t) / 0.012f);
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
