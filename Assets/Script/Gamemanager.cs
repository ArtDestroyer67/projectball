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
    public void ApplyVFX(int index,GameObject entity){
        Instantiate(VFX[index],entity.transform.position,Quaternion.identity);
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
        if (player == null) player = FindFirstObjectByType<Player>();
        if (player != null) SaveRespaenPoint(player.transform.position);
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
        Debug.Log("You win");
    }

    public void Lose()
    {
        if (isEndGame) return;
        isEndGame = true;
        isWin = false;
        Debug.Log("You lose");
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
