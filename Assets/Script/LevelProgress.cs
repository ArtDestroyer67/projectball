using UnityEngine;

// Which levels exist and which are unlocked.
//   - Level 1 is always unlocked.
//   - A level unlocks when the PREVIOUS level was passed (Gamemanager.Win() saves a record for the scene).
// To add a level: add its scene name to Scenes (and to File > Build Settings).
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

    // passed at least once (a win saves the best time)
    public static bool IsCleared(string scene) { return Gamemanager.GetBestTime(scene) >= 0f; }

    public static bool IsUnlocked(int index)
    {
        if (index < 0 || index >= Scenes.Length) return false;
        if (index == 0) return true;
        return IsCleared(Scenes[index - 1]);
    }

    // scene that follows this one, or null for the last level / a scene that is not a level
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

    // wipes all records, so only Level 1 stays unlocked
    public static void ResetAll()
    {
        for (int i = 0; i < Scenes.Length; i++) Gamemanager.ClearRecord(Scenes[i]);
        PlayerPrefs.DeleteKey(IntroSeenKey);
        PlayerPrefs.Save();
    }
}
