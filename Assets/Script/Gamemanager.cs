using UnityEngine;
using UnityEngine.SceneManagement;

public class Gamemanager : MonoBehaviour
{
    public int Hp = 3;
    public int Score = 0;
    public bool isEndGame;

    // ---- Week11 (UI) ----
    public bool isWin;
    public bool isPaused;
    public int MaxHp { get; private set; }

    // ---- Week11 (Sound / Shake) ----
    [Header("Week11 : Feedback (Sound / Shake)")]
    public float coinShakeDuration = 0.12f;
    public float coinShakeMagnitude = 0.06f;
    public bool HasKey;

    public GameObject[] VFX;

    // ---- Star rating (3 stars) ----
    [Header("Star Rating (3 stars)")]
    [Tooltip("Star 1: reach at least this score (coins + enemy kills). 0 = always given")]
    public int starScoreRequired = 50;
    [Tooltip("Star 2: finish the level within this many seconds")]
    public float starTimeLimit = 90f;
    // Star 3: collect ALL Gem objects in the scene (counted automatically, see Gem.cs)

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

    // Stars are only given when the player wins. index: 0 = score, 1 = time, 2 = gems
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
        // เดิมใช้ DontDestroyOnLoad + Destroy ตัวใหม่ -> พอกด Restart (โหลด scene ซ้ำ)
        // ตัวเก่าจะค้างอยู่พร้อม Hp/Score เดิมและ player ที่ถูก Destroy ไปแล้ว
        // เลยเปลี่ยนให้ทุก scene ใช้ Gamemanager ของ scene นั้นเอง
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
        Time.timeScale = 1f; // กันเกมค้าง (timeScale = 0) ข้าม scene
    }

    public void UpdateScore(int amount)
    {
        Score += amount;
        Debug.Log("current score : " + Score);

        // เก็บเหรียญ (คะแนนเพิ่ม) -> เสียงเหรียญ + จอสั่นเล็กน้อย
        if (amount > 0)
        {
            AudioManager.Instance.PlayCoin();
            CameraShake.Shake(coinShakeDuration, coinShakeMagnitude);
        }
    }

    // เรียกตอนเก็บกุญแจ (KeyPickup.cs เรียกให้แล้ว)
    public void CollectKey()
    {
        HasKey = true;
        AudioManager.Instance.PlayKey();
        Debug.Log("got key");
    }
    public GameObject ApplyVFX(int index,GameObject entity){
        return ApplyVFX(index, entity.transform.position);
    }

    // Spawns VFX[index] at a position. Returns the new object, or null when that slot is empty / missing.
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

        if (amount > 0) AudioManager.Instance.PlayDamage(); // เสียงโดน damage

        bool isDeath = Hp <= 0;
        if (isDeath) Lose();
        return isDeath;
    }

    /// <summary>
    ///////////////////// Week10//////////////////////
    /// </summary>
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
        // Level timer: only runs while playing (not paused / finished)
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
        if (player == null) return; // player อาจถูก Destroy ไปแล้วตอนตาย
        player.transform.position = Respawnpoint;
        player.ResetRigibody();
    }

    ///////////////////// Week11 : Pause / Restart / Win / Lose //////////////////////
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

    // Scene the Next Stage button loads: nextSceneName if it is set, otherwise the next level in LevelProgress
    public string ResolvedNextScene
    {
        get
        {
            if (!string.IsNullOrEmpty(nextSceneName)) return nextSceneName;
            return LevelProgress.NextSceneAfter(SceneManager.GetActiveScene().name) ?? "";
        }
    }

    // True when this level has a valid next scene -> the win panel shows the Next Stage button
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

    ///////////////////// Records (saved with PlayerPrefs, one per scene) //////////////////////
    private static string TimeKey(string scene)  { return "ball_best_time_" + scene; }
    private static string StarsKey(string scene) { return "ball_best_stars_" + scene; }

    // -1 = no record yet
    public static float GetBestTime(string scene)  { return PlayerPrefs.GetFloat(TimeKey(scene), -1f); }
    public static int GetBestStars(string scene)   { return PlayerPrefs.GetInt(StarsKey(scene), 0); }

    // forget the record of one scene (used by Settings > Reset Progress)
    public static void ClearRecord(string scene)
    {
        PlayerPrefs.DeleteKey(TimeKey(scene));
        PlayerPrefs.DeleteKey(StarsKey(scene));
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
