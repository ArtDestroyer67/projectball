using UnityEngine;

// Player settings (volumes + fullscreen), saved with PlayerPrefs.
// Values are cached, so it is cheap to read them every frame (AudioManager does).
//   GameSettings.Master / Music / Sfx   0..1
//   GameSettings.Fullscreen             true / false
public static class GameSettings
{
    private const string MasterKey = "ball_vol_master";
    private const string MusicKey = "ball_vol_music";
    private const string SfxKey = "ball_vol_sfx";
    private const string FullscreenKey = "ball_fullscreen";

    public static event System.Action Changed;

    private static bool loaded;
    private static float master = 1f, music = 1f, sfx = 1f;

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        master = PlayerPrefs.GetFloat(MasterKey, 1f);
        music = PlayerPrefs.GetFloat(MusicKey, 1f);
        sfx = PlayerPrefs.GetFloat(SfxKey, 1f);
    }

    public static float Master
    {
        get { Load(); return master; }
        set { Load(); master = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MasterKey, master); Raise(); }
    }

    public static float Music
    {
        get { Load(); return music; }
        set { Load(); music = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, music); Raise(); }
    }

    public static float Sfx
    {
        get { Load(); return sfx; }
        set { Load(); sfx = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, sfx); Raise(); }
    }

    public static bool Fullscreen
    {
        get { return PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) == 1; }
        set
        {
            PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
            Screen.fullScreen = value;
            Raise();
        }
    }

    public static void Save() { PlayerPrefs.Save(); }

    private static void Raise() { if (Changed != null) Changed(); }

    // re-apply the saved fullscreen choice when the game starts (nothing changes until the player picked one)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySaved()
    {
        if (PlayerPrefs.HasKey(FullscreenKey)) Screen.fullScreen = PlayerPrefs.GetInt(FullscreenKey) == 1;
    }
}
