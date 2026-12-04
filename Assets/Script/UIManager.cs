using UnityEngine;
using UnityEngine.UI;

// แสดง HP (เป็น sprite หัวใจ) / Score / Win-Lose / Pause menu โดยอ่านค่าจาก Gamemanager
// (ใช้ Update อ่านค่าตรง ๆ จึงทำงานได้แม้ Time.timeScale = 0)
// + Timer / Gem counter (HUD) และหน้าผลลัพธ์แบบ 3 ดาว (สร้างอัตโนมัติถ้ายังไม่มี)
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

    [Header("Star Rating (auto-built when empty)")]
    public bool autoBuildExtras = true;
    public Text timerText;
    public Text gemText;
    public Sprite starSprite;       // empty = generated star

    private Image[] hearts;

    // result panel pieces
    private readonly Image[] resultStars = new Image[3];
    private readonly Image[] goalIcons = new Image[3];
    private readonly Text[] goalTexts = new Text[3];
    private readonly bool[] starRevealed = new bool[3];
    private Text timeResultText;
    private float endTimer;

    private static readonly Color StarOn = new Color(1f, 0.82f, 0.15f, 1f);
    private static readonly Color StarOff = new Color(0.28f, 0.28f, 0.3f, 0.9f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private void Start()
    {
        BuildHearts();
        if (autoBuildExtras) BuildExtras();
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

    // ---------- Extras: timer, gem counter, 3-star result, Main Menu buttons ----------
    private void BuildExtras()
    {
        if (starSprite == null) starSprite = ProceduralSprites.Star();
        var root = transform;

        if (timerText == null)
            timerText = UIBuilder.MakeText(root, "Timer Text", "Time 0:00.0", 56, TextAnchor.UpperCenter,
                new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(1000, 80));
        if (gemText == null)
            gemText = UIBuilder.MakeText(root, "Gem Text", "Gems 0 / 0", 56, TextAnchor.UpperLeft,
                new Vector2(0, 1), new Vector2(30, -215), new Vector2(600, 80));

        if (pausePanel != null && pausePanel.transform.Find("Menu Button") == null)
        {
            var menu = UIBuilder.MakeButton(pausePanel.transform, "Menu Button", "Main Menu", Center,
                new Vector2(0, -280), new Vector2(420, 120), new Color(0.35f, 0.35f, 0.42f, 1f));
            menu.onClick.AddListener(OnMenuClicked);
        }

        if (endPanel != null) BuildResultPanel();
    }

    private void BuildResultPanel()
    {
        var p = endPanel.transform;

        // Move the old Win/Lose text + Restart button to make room for the stars
        if (resultText != null) resultText.rectTransform.anchoredPosition = new Vector2(0, 400);
        foreach (var b in endPanel.GetComponentsInChildren<Button>(true))
        {
            if (b.name == "Menu Button") continue;
            b.GetComponent<RectTransform>().anchoredPosition = new Vector2(-250, -340);
            break;
        }

        if (p.Find("Menu Button") == null)
        {
            var menu = UIBuilder.MakeButton(p, "Menu Button", "Main Menu", Center,
                new Vector2(250, -340), new Vector2(420, 120), new Color(0.35f, 0.35f, 0.42f, 1f));
            menu.onClick.AddListener(OnMenuClicked);
        }

        // Three big stars
        for (int i = 0; i < 3; i++)
        {
            resultStars[i] = UIBuilder.MakeImage(p, "Result Star " + (i + 1), starSprite, Center,
                new Vector2((i - 1) * 190f, 215f), new Vector2(160, 160));
            resultStars[i].color = StarOff;
        }

        // One line per star goal: icon + text
        float[] rowY = { 70f, -10f, -90f };
        for (int i = 0; i < 3; i++)
        {
            goalIcons[i] = UIBuilder.MakeImage(p, "Goal Icon " + (i + 1), starSprite, Center,
                new Vector2(-520f, rowY[i]), new Vector2(64, 64));
            goalIcons[i].color = StarOff;
            goalTexts[i] = UIBuilder.MakeText(p, "Goal Text " + (i + 1), "", 46, TextAnchor.MiddleLeft,
                Center, new Vector2(40f, rowY[i]), new Vector2(1000, 70));
        }

        timeResultText = UIBuilder.MakeText(p, "Time Result", "", 44, TextAnchor.MiddleCenter,
            Center, new Vector2(0, -175), new Vector2(1400, 70));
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

        if (timerText != null)
        {
            timerText.text = "Time " + Gamemanager.FormatTime(gm.ElapsedTime)
                             + " / " + Gamemanager.FormatTime(gm.starTimeLimit);
            timerText.color = gm.TimeGoalMet ? Color.white : new Color(1f, 0.4f, 0.4f); // red = time star lost
        }
        if (gemText != null) gemText.text = "Gems " + gm.GemsCollected + " / " + gm.GemsTotal;

        if (pausePanel != null) pausePanel.SetActive(gm.isPaused && !gm.isEndGame);
        if (endPanel != null)   endPanel.SetActive(gm.isEndGame);

        if (gm.isEndGame && resultText != null)
        {
            resultText.text = gm.isWin ? "YOU WIN!" : "YOU LOSE";
            resultText.color = gm.isWin ? new Color(0.4f, 1f, 0.4f) : new Color(1f, 0.4f, 0.4f);
        }

        if (gm.isEndGame) UpdateResult(gm);
        else ResetResult();

        bool canPlay = !gm.isPaused && !gm.isEndGame;
        if (pauseButton != null) pauseButton.interactable = canPlay;
    }

    private void ResetResult()
    {
        endTimer = 0f;
        for (int i = 0; i < 3; i++) starRevealed[i] = false;
    }

    // Stars pop in one by one (uses unscaled time, so it works while Time.timeScale = 0)
    private void UpdateResult(Gamemanager gm)
    {
        if (resultStars[0] == null) return;

        endTimer += Time.unscaledDeltaTime;

        string[] lines =
        {
            "Reach " + gm.starScoreRequired + " score   (you: " + gm.Score + ")",
            "Finish within " + Gamemanager.FormatTime(gm.starTimeLimit) + "   (you: " + Gamemanager.FormatTime(gm.ElapsedTime) + ")",
            "Collect all gems   (" + gm.GemsCollected + " / " + gm.GemsTotal + ")"
        };

        for (int i = 0; i < 3; i++)
        {
            goalTexts[i].text = lines[i];

            float revealAt = 0.5f + 0.55f * i;
            bool shown = endTimer >= revealAt;
            bool earned = shown && gm.IsStarEarned(i);
            Color c = earned ? StarOn : StarOff;

            resultStars[i].color = c;
            goalIcons[i].color = c;

            float pop = 1f;
            if (earned)
            {
                float k = Mathf.Clamp01((endTimer - revealAt) / 0.3f);
                pop = 1f + 0.8f * (1f - k) * (1f - k);
            }
            resultStars[i].rectTransform.localScale = new Vector3(pop, pop, 1f);

            if (shown && !starRevealed[i])
            {
                starRevealed[i] = true;
                if (earned) AudioManager.Instance.PlayCoin();
            }
        }

        if (timeResultText != null)
        {
            string t = "Time  " + Gamemanager.FormatTime(gm.ElapsedTime);
            float best = gm.BestTime;
            if (gm.isWin && best >= 0f) t += "      Best  " + Gamemanager.FormatTime(best);
            if (gm.isWin && gm.NewRecord) t += "   NEW RECORD!";
            timeResultText.text = t;
            timeResultText.color = (gm.isWin && gm.NewRecord) ? StarOn : Color.white;
        }
    }

    // ---- ผูกกับ Button.onClick ----
    public void OnPauseClicked()   { if (Gamemanager.instance != null) Gamemanager.instance.Pause(); }
    public void OnResumeClicked()  { if (Gamemanager.instance != null) Gamemanager.instance.Resume(); }
    public void OnRestartClicked() { if (Gamemanager.instance != null) Gamemanager.instance.Restart(); }
    public void OnMenuClicked()    { if (Gamemanager.instance != null) Gamemanager.instance.GoToMenu(); }
}
