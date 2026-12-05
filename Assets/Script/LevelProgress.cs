using UnityEngine;

public static class LevelProgress
{
    public static readonly string[] Scenes = { "Level1", "Level2", "Level3" };

    public const string IntroSeenKey = "ball_intro_seen";

    public static int Count { get { return Scenes.Length; } }

    public static string DisplayName(int index) { return "LEVEL " + (index + 1); }

    public static int IndexOf(string scene)
    {
        for (int i = 0; i < Scenes.Length; i++) if (Scenes[i] == scene) return i;
        return -1;
    }

    public static bool IsCleared(string scene) { return Gamemanager.GetBestTime(scene) >= 0f; }

    public static bool IsUnlocked(int index)
    {
        if (index < 0 || index >= Scenes.Length) return false;
        if (index == 0) return true;
        return IsCleared(Scenes[index - 1]);
    }

    public static string NextSceneAfter(string scene)
    {
        int i = IndexOf(scene);
        if (i < 0 || i + 1 >= Scenes.Length) return null;
        return Scenes[i + 1];
    }

    public static int TotalStars()
    {
        int n = 0;
        for (int i = 0; i < Scenes.Length; i++) n += Gamemanager.GetBestStars(Scenes[i]);
        return n;
    }

    public static int ClearedCount()
    {
        int n = 0;
        for (int i = 0; i < Scenes.Length; i++) if (IsCleared(Scenes[i])) n++;
        return n;
    }

    public static void ResetAll()
    {
        for (int i = 0; i < Scenes.Length; i++) Gamemanager.ClearRecord(Scenes[i]);
        PlayerPrefs.DeleteKey(IntroSeenKey);
        PlayerPrefs.Save();
    }
}
