using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    public AudioClip bgmClip;

    public AudioClip coinClip, damageClip, keyClip;
    public AudioClip jumpClip, slamStartClip, slamLandClip, dashClip, impulseClip;
    public AudioClip hitClip;
    public AudioClip[] splatClips;
    public AudioClip bossIntroClip, bossWarningClip, bossShootClip, bossHitClip, explosionClip;
    public AudioClip winClip, loseClip, clickClip;

    [Range(0f, 1f)] public float masterVolume = 0.8f;

    private const float PausedMusicFactor = 0.3f;

    private AudioSource sfxSource;
    private AudioSource bgmSource;
    private readonly Dictionary<AudioClip, float> lastPlayed = new Dictionary<AudioClip, float>();
    private bool autoCreated;
    private static bool creatingAuto;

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

    // The first AudioManager lives on between scenes and keeps the sounds.
    // The AudioManager of every later scene only hands over that scene's music.
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            if (instance.autoCreated) Destroy(instance.gameObject);
            else
            {
                instance.PlayBgm(bgmClip);
                Destroy(gameObject);
                return;
            }
        }

        autoCreated = creatingAuto;
        instance = this;
        DontDestroyOnLoad(gameObject);

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
    }

    private void Start()
    {
        if (instance == this) PlayBgm(bgmClip);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        if (bgmSource == null) return;
        var gm = Gamemanager.instance;
        bool quiet = gm != null && (gm.isPaused || gm.isEndGame);
        float target = (quiet ? PausedMusicFactor : 1f) * masterVolume * GameSettings.Master * GameSettings.Music;
        bgmSource.volume = Mathf.MoveTowards(bgmSource.volume, target, 2f * Time.unscaledDeltaTime);
    }

    public void PlayBgm() { PlayBgm(bgmClip); }

    public void PlayBgm(AudioClip clip)
    {
        if (clip == null) { StopBgm(); return; }
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;
        bgmSource.clip = clip;
        bgmSource.volume = 0f;
        bgmSource.Play();
    }

    public void StopBgm() { bgmSource.Stop(); }

    public void PlayCoin()        { Play(coinClip); }
    public void PlayDamage()      { Play(damageClip); }
    public void PlayKey()         { Play(keyClip); }
    public void PlayJump()        { Play(jumpClip, 0.05f); }
    public void PlaySlamStart()   { Play(slamStartClip); }
    public void PlaySlamLand()    { Play(slamLandClip); }
    public void PlayGrapple(bool dash) { Play(dash ? dashClip : impulseClip); }
    public void PlayHit()         { Play(hitClip, 0.04f); }
    public void PlayBossIntro()   { Play(bossIntroClip); }
    public void PlayBossWarning() { Play(bossWarningClip); }
    public void PlayBossShoot()   { Play(bossShootClip, 0.06f); }
    public void PlayBossHit()     { Play(bossHitClip); }
    public void PlayExplosion()   { Play(explosionClip); }
    public void PlayWin()         { Play(winClip); }
    public void PlayLose()        { Play(loseClip); }
    public void PlayClick()       { Play(clickClip); }

    public void PlaySplat()
    {
        if (splatClips == null || splatClips.Length == 0) return;
        Play(splatClips[Random.Range(0, splatClips.Length)], 0.04f);
    }

    // minGap stops the same sound from stacking when it is triggered several times at once
    private void Play(AudioClip clip, float minGap = 0f)
    {
        if (clip == null) return;
        float now = Time.unscaledTime;
        float last;
        if (minGap > 0f && lastPlayed.TryGetValue(clip, out last) && now - last < minGap) return;
        lastPlayed[clip] = now;
        sfxSource.PlayOneShot(clip, masterVolume * GameSettings.Master * GameSettings.Sfx);
    }
}
