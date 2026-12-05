using UnityEngine;
using UnityEngine.SceneManagement;

public class Gamemanager : MonoBehaviour
{
    public int Hp = 3;
    public int Score = 0;
    public bool isEndGame;

    public bool isWin;
    public bool isPaused;
    public int MaxHp { get; private set; }

    [Header("Week11 : Feedback (Sound / Shake)")]
    public float coinShakeDuration = 0.12f;
    public float coinShakeMagnitude = 0.06f;
    public bool HasKey;

    public GameObject[] VFX;

    [Header("Star Rating (3 stars)")]
    [Tooltip("Star 1: reach at least this score (coins + enemy kills). 0 = always given")]
    public int starScoreRequired = 50;
    [Tooltip("Star 2: finish the level within this many seconds")]
    public float starTimeLimit = 90f;

    [Header("Scenes")]
    public string menuSceneName = "MainMenu";
    [Tooltip("Scene the \"Next Stage\" button on the win panel loads (must be in Build Settings). Empty = no Next Stage button")]
    public string nextSceneName = "";

    public float ElapsedTime { get; private set; }
    public int GemsTotal { get; private set; }
    public int GemsCollected { get; private set; }
    public bool NewRecord { get; private set; }

    public bool ScoreGoalMet { get { return Score >= starScoreRequired; } }
    public bool TimeGoalMet  { get { return ElapsedTime <= starTimeLimit; } }
    public bool GemGoalMet   { get { return GemsTotal > 0 && GemsCollected >= GemsTotal; } }

    public bool IsStarEarned(int index)
    {
        if (!isWin) return false;
        switch (index)
        {
            case 0: return ScoreGoalMet;
            case 1: return TimeGoalMet;
            case 2: return GemGoalMet;
        }
        return false;
    }

    public int Stars
    {
        get
        {
            int n = 0;
            for (int i = 0; i < 3; i++) if (IsStarEarned(i)) n++;
            return n;
        }
    }

    public static Gamemanager instance;

    private void Awake()
    {

        instance = this;
        Time.timeScale = 1f;

        if (Hp <= 0)
        {
            Debug.LogWarning("Gamemanager.Hp <= 0 -> ตั้งเป็น 3 ให้อัตโนมัติ");
            Hp = 3;
        }
        MaxHp = Hp;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        Time.timeScale = 1f;
    }

    public void UpdateScore(int amount)
    {
        Score += amount;
        Debug.Log("current score : " + Score);

        if (amount > 0)
        {
            AudioManager.Instance.PlayCoin();
            CameraShake.Shake(coinShakeDuration, coinShakeMagnitude);
        }
    }

    public void CollectKey()
    {
        HasKey = true;
        AudioManager.Instance.PlayKey();
        Debug.Log("got key");
    }
    public GameObject ApplyVFX(int index,GameObject entity){
        return ApplyVFX(index, entity.transform.position);
    }

    public GameObject ApplyVFX(int index, Vector3 position){
        if (VFX == null || index < 0 || index >= VFX.Length || VFX[index] == null)
        {
            Debug.LogWarning("Gamemanager: VFX[" + index + "] is not assigned");
            return null;
        }
        return Instantiate(VFX[index], position, Quaternion.identity);
    }

    public bool TakeDamage(int amount)
    {
        ApplyVFX(0,player.gameObject);
        if (isEndGame) return Hp <= 0;

        Hp -= amount;
        Debug.Log("current hp : " + Hp);

        if (amount > 0) AudioManager.Instance.PlayDamage();

        bool isDeath = Hp <= 0;
        if (isDeath) Lose();
        return isDeath;
    }

    public Vector3 Respawnpoint;
    public Player player;

    public void Start()
    {
        GemsTotal = FindObjectsByType<Gem>(FindObjectsSortMode.None).Length;
        if (player == null) player = FindFirstObjectByType<Player>();
        if (player != null) SaveRespaenPoint(player.transform.position);
    }

    private void Update()
    {

        if (isEndGame || isPaused) return;
        ElapsedTime += Time.deltaTime;
    }

    public void CollectGem()
    {
        GemsCollected++;
        AudioManager.Instance.PlayKey();
        CameraShake.Shake(coinShakeDuration, coinShakeMagnitude);
        Debug.Log("gem " + GemsCollected + " / " + GemsTotal);
    }

    public void SaveRespaenPoint(Vector3 point)
    {
        Respawnpoint = point;
    }

    public void ResetPosition()
    {
        if (player == null) return;
        player.transform.position = Respawnpoint;
        player.ResetRigibody();
    }

    public void Pause()
    {
        if (isEndGame) return;
        isPaused = true;
        Time.timeScale = 0f;
    }

    public void Resume()
    {
        isPaused = false;
        Time.timeScale = 1f;
    }

    public void Win()
    {
        if (isEndGame) return;
        isEndGame = true;
        isWin = true;
        AudioManager.Instance.PlayWin();
        SaveRecord();
        Debug.Log("You win  stars: " + Stars + "  time: " + FormatTime(ElapsedTime));
    }

    public void Lose()
    {
        if (isEndGame) return;
        isEndGame = true;
        isWin = false;
        AudioManager.Instance.PlayLose();
        Debug.Log("You lose");
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenu.MenuSceneName(menuSceneName));
    }

    public string ResolvedNextScene
    {
        get
        {
            if (!string.IsNullOrEmpty(nextSceneName)) return nextSceneName;
            int i = System.Array.IndexOf(Levels, SceneManager.GetActiveScene().name);
            return i >= 0 && i + 1 < Levels.Length ? Levels[i + 1] : "";
        }
    }

    public bool HasNextStage
    {
        get
        {
            string next = ResolvedNextScene;
            return !string.IsNullOrEmpty(next) && Application.CanStreamedLevelBeLoaded(next);
        }
    }

    public void GoToNextStage()
    {
        if (!HasNextStage)
        {
            Debug.LogWarning("Gamemanager: next scene \"" + ResolvedNextScene + "\" is empty or not in Build Settings");
            return;
        }
        Time.timeScale = 1f;
        SceneManager.LoadScene(ResolvedNextScene);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private static string TimeKey(string scene)  { return "ball_best_time_" + scene; }
    private static string StarsKey(string scene) { return "ball_best_stars_" + scene; }

    public static float GetBestTime(string scene)  { return PlayerPrefs.GetFloat(TimeKey(scene), -1f); }
    public static int GetBestStars(string scene)   { return PlayerPrefs.GetInt(StarsKey(scene), 0); }

    public static void ClearRecord(string scene)
    {
        PlayerPrefs.DeleteKey(TimeKey(scene));
        PlayerPrefs.DeleteKey(StarsKey(scene));
    }

    private static readonly string[] Levels = { "Level1", "Level2", "Level3" };

    public static int LevelCount { get { return Levels.Length; } }

    public static int ClearedCount()
    {
        int n = 0;
        foreach (var level in Levels) if (GetBestTime(level) >= 0f) n++;
        return n;
    }

    public static int TotalStars()
    {
        int n = 0;
        foreach (var level in Levels) n += GetBestStars(level);
        return n;
    }

    public static void ClearAllRecords()
    {
        foreach (var level in Levels) ClearRecord(level);
        PlayerPrefs.Save();
    }

    private void SaveRecord()
    {
        string scene = SceneManager.GetActiveScene().name;

        float best = GetBestTime(scene);
        NewRecord = best < 0f || ElapsedTime < best;
        if (NewRecord) PlayerPrefs.SetFloat(TimeKey(scene), ElapsedTime);

        if (Stars > GetBestStars(scene)) PlayerPrefs.SetInt(StarsKey(scene), Stars);
        PlayerPrefs.Save();
    }

    public float BestTime { get { return GetBestTime(SceneManager.GetActiveScene().name); } }

    public static string FormatTime(float seconds)
    {
        if (seconds < 0f) seconds = 0f;
        int m = (int)(seconds / 60f);
        float s = seconds - m * 60f;
        return m + ":" + s.ToString("00.0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
