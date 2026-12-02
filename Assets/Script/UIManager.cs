using UnityEngine;
using UnityEngine.UI;

// แสดง HP (เป็น sprite หัวใจ) / Score / Win-Lose / Pause menu โดยอ่านค่าจาก Gamemanager
// (ใช้ Update อ่านค่าตรง ๆ จึงทำงานได้แม้ Time.timeScale = 0)
public class UIManager : MonoBehaviour
{
    [Header("HP (Sprite)")]
    public Transform heartContainer;   // ที่วางหัวใจ (มี HorizontalLayoutGroup)
    public Sprite heartFull;           // หัวใจที่ยังเหลือ
    public Sprite heartEmpty;          // หัวใจที่เสียไป (ว่างได้ = ซ่อน)
    public float heartSize = 90f;

    [Header("HUD")]
    public Text scoreText;
    public Button pauseButton;

    [Header("Panels")]
    public GameObject pausePanel;   // มีปุ่ม Resume + Restart
    public GameObject endPanel;     // ข้อความ Win/Lose + ปุ่ม Restart
    public Text resultText;

    private Image[] hearts;

    private void Start()
    {
        BuildHearts();
    }

    // สร้างหัวใจตามจำนวน HP เริ่มต้น (Gamemanager.MaxHp)
    private void BuildHearts()
    {
        var gm = Gamemanager.instance;
        if (gm == null || heartContainer == null) return;

        for (int i = heartContainer.childCount - 1; i >= 0; i--)
            Destroy(heartContainer.GetChild(i).gameObject);

        hearts = new Image[gm.MaxHp];
        for (int i = 0; i < hearts.Length; i++)
        {
            var go = new GameObject("Heart " + (i + 1), typeof(RectTransform), typeof(Image));
            go.transform.SetParent(heartContainer, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(heartSize, heartSize);
            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            hearts[i] = img;
        }
    }

    private void Update()
    {
        var gm = Gamemanager.instance;
        if (gm == null) return;

        if (hearts == null) BuildHearts();
        if (hearts != null)
        {
            for (int i = 0; i < hearts.Length; i++)
            {
                bool alive = i < gm.Hp;
                var sprite = alive ? heartFull : heartEmpty;
                hearts[i].sprite = sprite;
                hearts[i].enabled = sprite != null;
            }
        }

        if (scoreText != null) scoreText.text = "Score : " + gm.Score;

        if (pausePanel != null) pausePanel.SetActive(gm.isPaused && !gm.isEndGame);
        if (endPanel != null)   endPanel.SetActive(gm.isEndGame);

        if (gm.isEndGame && resultText != null)
        {
            resultText.text = gm.isWin ? "YOU WIN!" : "YOU LOSE";
            resultText.color = gm.isWin ? new Color(0.4f, 1f, 0.4f) : new Color(1f, 0.4f, 0.4f);
        }

        bool canPlay = !gm.isPaused && !gm.isEndGame;
        if (pauseButton != null) pauseButton.interactable = canPlay;
    }

    // ---- ผูกกับ Button.onClick ----
    public void OnPauseClicked()   { if (Gamemanager.instance != null) Gamemanager.instance.Pause(); }
    public void OnResumeClicked()  { if (Gamemanager.instance != null) Gamemanager.instance.Resume(); }
    public void OnRestartClicked() { if (Gamemanager.instance != null) Gamemanager.instance.Restart(); }
}
