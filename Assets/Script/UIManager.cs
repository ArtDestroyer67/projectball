using TMPro;
using UnityEngine;
using UnityEngine.UI;

// แสดง HP (เป็น sprite หัวใจ) / Score / Win-Lose / Pause menu โดยอ่านค่าจาก Gamemanager
// (ใช้ Update อ่านค่าตรง ๆ จึงทำงานได้แม้ Time.timeScale = 0)
// + Timer / Gem counter (HUD) และหน้าผลลัพธ์แบบ 3 ดาว
//
// Text: every label can be a TextMeshPro text (*TMP fields, made by Tools > Ball > Build UI in Current Scene)
// OR an old UI Text (scoreText ... fields, kept so older scenes like Level01 still work).
// Anything that is still empty is built automatically when the game starts.
public class UIManager : MonoBehaviour
{
    [Header("HP (Sprite)")]
    public Transform heartContainer;   // ที่วางหัวใจ (มี HorizontalLayoutGroup)
    public Sprite heartFull;           // หัวใจที่ยังเหลือ
    public Sprite heartEmpty;          // หัวใจที่เสียไป (ว่างได้ = ซ่อน)
    public float heartSize = 90f;

    [Header("HUD - TextMeshPro")]
    public TMP_Text scoreTMP;
    public TMP_Text timerTMP;
    public TMP_Text gemTMP;
    public TMP_FontAsset font;         // empty = TMP default font
    [Tooltip("Text before the gem numbers. Empty when a gem icon is next to the text")]
    public string gemPrefix = "Gems ";

    [Header("HUD - old UI Text (older scenes)")]
    public Text scoreText;
    public Button pauseButton;

    [Header("Panels")]
    public GameObject pausePanel;   // มีปุ่ม Resume + Restart
    public GameObject endPanel;     // ข้อความ Win/Lose + ปุ่ม Restart
    public TMP_Text resultTMP;
    [Tooltip("Shown on the win panel only when Gamemanager.nextSceneName is set. Empty = built automatically")]
    public Button nextStageButton;
    [Tooltip("Always show the Next Stage button (for placing / testing it). OFF = only after a win when Gamemanager.nextSceneName is set")]
    public bool alwaysShowNextButton = false;
    public Text resultText;

    [Header("Result panel pieces (3 stars)")]
    public Image[] resultStarImages = new Image[3];
    public Image[] goalIconImages = new Image[3];
    public TMP_Text[] goalTMP = new TMP_Text[3];
    public TMP_Text timeResultTMP;

    [Header("Star Rating (auto-built when empty)")]
    public bool autoBuildExtras = true;
    public Text timerText;
    public Text gemText;
    public Sprite starSprite;       // empty = generated star

    // One wrapper so the code does not care if a label is a TMP text or an old Text
    private struct Label
    {
        private readonly Text legacy;
        private readonly TMP_Text tmp;
        public Label(Text legacyText, TMP_Text tmpText) { legacy = legacyText; tmp = tmpText; }
        public bool IsSet { get { return legacy != null || tmp != null; } }
        public RectTransform Rect { get { return legacy != null ? legacy.rectTransform : (tmp != null ? tmp.rectTransform : null); } }
        public void Set(string value)
        {
            if (legacy != null) legacy.text = value;
            if (tmp != null) tmp.text = value;
        }
        public void SetColor(Color c)
        {
            if (legacy != null) legacy.color = c;
            if (tmp != null) tmp.color = c;
        }
    }

    private Label score, timer, gem, result, timeResult;
    private readonly Label[] goals = new Label[3];

    private Image[] hearts;

    // result panel pieces
    private readonly Image[] resultStars = new Image[3];
    private readonly Image[] goalIcons = new Image[3];
    private readonly bool[] starRevealed = new bool[3];
    private float endTimer;

    private static readonly Color StarOn = Color.white;   // earned star
    private static readonly Color RecordColor = new Color(1f, 0.82f, 0.15f, 1f);   // "new record" time highlight
    private static readonly Color StarOff = new Color(0.28f, 0.28f, 0.3f, 0.9f);
    private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    private void Start()
    {
        score = new Label(scoreText, scoreTMP);
        timer = new Label(timerText, timerTMP);
        gem = new Label(gemText, gemTMP);
        result = new Label(resultText, resultTMP);
        timeResult = new Label(null, timeResultTMP);
        for (int i = 0; i < 3; i++)
        {
            resultStars[i] = (resultStarImages != null && i < resultStarImages.Length) ? resultStarImages[i] : null;
            goalIcons[i] = (goalIconImages != null && i < goalIconImages.Length) ? goalIconImages[i] : null;
            goals[i] = new Label(null, (goalTMP != null && i < goalTMP.Length) ? goalTMP[i] : null);
        }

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

    // ---------- Extras: timer, gem counter, 3-star result, Main Menu buttons (only what is missing) ----------
    private void BuildExtras()
    {
        if (starSprite == null) starSprite = ProceduralSprites.Star();
        var root = transform;

        if (!timer.IsSet)
            timer = new Label(null, UIBuilder.MakeTMP(root, "Timer Text", "Time 0:00.0", 56, TextAlignmentOptions.Top,
                new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(1000, 80), font));
        if (!gem.IsSet)
            gem = new Label(null, UIBuilder.MakeTMP(root, "Gem Text", "Gems 0 / 0", 56, TextAlignmentOptions.TopLeft,
                new Vector2(0, 1), new Vector2(30, -215), new Vector2(600, 80), font));

        if (pausePanel != null && pausePanel.transform.Find("Menu Button") == null)
        {
            var menu = UIBuilder.MakeTMPButton(pausePanel.transform, "Menu Button", "Main Menu", Center,
                new Vector2(0, -280), new Vector2(420, 120), new Color(0.35f, 0.35f, 0.42f, 1f), font);
            menu.onClick.AddListener(OnMenuClicked);
        }

        if (endPanel != null && resultStars[0] == null) BuildResultPanel();
        if (endPanel != null) SetupNextButton();
    }

    // ---------- Next Stage button (win panel) ----------
    private int nextLayout = -1;   // -1 = not laid out yet, 0 = two buttons, 1 = three buttons

    private void SetupNextButton()
    {
        if (nextStageButton == null)
        {
            var found = endPanel.transform.Find("Next Button");
            if (found != null) nextStageButton = found.GetComponent<Button>();
        }
        if (nextStageButton == null)
        {
            nextStageButton = UIBuilder.MakeTMPButton(endPanel.transform, "Next Button", "Next Stage", Center,
                new Vector2(0, -340), new Vector2(420, 120), new Color(0.2f, 0.65f, 0.3f, 1f), font);
        }
        // only add a listener when the editor tool did not already wire one
        if (nextStageButton.onClick.GetPersistentEventCount() == 0)
            nextStageButton.onClick.AddListener(OnNextStageClicked);
    }

    // Win + a next scene set -> Restart | Next Stage | Main Menu. Otherwise Restart | Main Menu.
    private void UpdateNextButton(Gamemanager gm)
    {
        if (nextStageButton == null || endPanel == null) return;

        bool show = alwaysShowNextButton || (gm.isEndGame && gm.isWin && gm.HasNextStage);
        int layout = show ? 1 : 0;
        // Only act when the state changes, so you can still enable / edit the button by hand while playing
        if (layout == nextLayout) return;
        nextLayout = layout;
        nextStageButton.gameObject.SetActive(show);

        foreach (var b in endPanel.GetComponentsInChildren<Button>(true))
        {
            var rt = b.GetComponent<RectTransform>();
            float y = rt.anchoredPosition.y;
            if (b == nextStageButton) rt.anchoredPosition = new Vector2(0f, y);
            else if (b.name == "Menu Button") rt.anchoredPosition = new Vector2(layout == 1 ? 460f : 250f, y);
            else rt.anchoredPosition = new Vector2(layout == 1 ? -460f : -250f, y);
        }
    }

    private void BuildResultPanel()
    {
        var p = endPanel.transform;

        // Move the old Win/Lose text + Restart button to make room for the stars
        if (result.IsSet) result.Rect.anchoredPosition = new Vector2(0, 400);
        foreach (var b in endPanel.GetComponentsInChildren<Button>(true))
        {
            if (b.name == "Menu Button") continue;
            b.GetComponent<RectTransform>().anchoredPosition = new Vector2(-250, -340);
            break;
        }

        if (p.Find("Menu Button") == null)
        {
            var menu = UIBuilder.MakeTMPButton(p, "Menu Button", "Main Menu", Center,
                new Vector2(250, -340), new Vector2(420, 120), new Color(0.35f, 0.35f, 0.42f, 1f), font);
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
            goals[i] = new Label(null, UIBuilder.MakeTMP(p, "Goal Text " + (i + 1), "", 46, TextAlignmentOptions.Left,
                Center, new Vector2(40f, rowY[i]), new Vector2(1000, 70), font));
        }

        timeResult = new Label(null, UIBuilder.MakeTMP(p, "Time Result", "", 44, TextAlignmentOptions.Center,
            Center, new Vector2(0, -175), new Vector2(1400, 70), font));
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

        score.Set("Score : " + gm.Score);

        timer.Set("Time " + Gamemanager.FormatTime(gm.ElapsedTime)
                  + " / " + Gamemanager.FormatTime(gm.starTimeLimit));
        timer.SetColor(gm.TimeGoalMet ? Color.white : new Color(1f, 0.4f, 0.4f)); // red = time star lost
        gem.Set(gemPrefix + gm.GemsCollected + " / " + gm.GemsTotal);

        if (pausePanel != null) pausePanel.SetActive(gm.isPaused && !gm.isEndGame);
        if (endPanel != null)   endPanel.SetActive(gm.isEndGame);
        UpdateNextButton(gm);

        if (gm.isEndGame)
        {
            result.Set(gm.isWin ? "YOU WIN!" : "YOU LOSE");
            result.SetColor(gm.isWin ? new Color(0.4f, 1f, 0.4f) : new Color(1f, 0.4f, 0.4f));
            UpdateResult(gm);
        }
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
            goals[i].Set(lines[i]);

            float revealAt = 0.5f + 0.55f * i;
            bool shown = endTimer >= revealAt;
            bool earned = shown && gm.IsStarEarned(i);
            Color c = earned ? StarOn : StarOff;

            resultStars[i].color = c;
            if (goalIcons[i] != null) goalIcons[i].color = c;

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

        if (timeResult.IsSet)
        {
            string t = "Time  " + Gamemanager.FormatTime(gm.ElapsedTime);
            float best = gm.BestTime;
            if (gm.isWin && best >= 0f) t += "      Best  " + Gamemanager.FormatTime(best);
            if (gm.isWin && gm.NewRecord) t += "   NEW RECORD!";
            timeResult.Set(t);
            timeResult.SetColor((gm.isWin && gm.NewRecord) ? RecordColor : Color.white);
        }
    }

    // ---- ผูกกับ Button.onClick ----
    public void OnPauseClicked()   { AudioManager.Instance.PlayClick(); if (Gamemanager.instance != null) Gamemanager.instance.Pause(); }
    public void OnResumeClicked()  { AudioManager.Instance.PlayClick(); if (Gamemanager.instance != null) Gamemanager.instance.Resume(); }
    public void OnRestartClicked() { if (Gamemanager.instance != null) Gamemanager.instance.Restart(); }
    public void OnMenuClicked()    { if (Gamemanager.instance != null) Gamemanager.instance.GoToMenu(); }
    public void OnNextStageClicked() { if (Gamemanager.instance != null) Gamemanager.instance.GoToNextStage(); }
}
