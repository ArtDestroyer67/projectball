using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu: scrolling seamless background + Play / Settings / Quit.
//   Play      -> Level Select scene (levels unlock one by one)
//   Settings  -> volume sliders, fullscreen, reset progress
// Easy use:
//   - Open the scene "MainMenu" and press Play  (the default UI builds itself), or
//   - Add an empty GameObject with this script to any scene, or
//   - Tools > Ball > Create Main Menu UI in Current Scene  (spawns real, editable UI objects)
public class MainMenu : MonoBehaviour
{
    private const string CanvasName = "Main Menu Canvas";

    [Header("Scenes")]
    public string levelSceneName = "Level1";
    [Tooltip("Scene opened by Play. Empty (or not in Build Settings) = old behaviour: intro cutscene, then the level")]
    public string levelSelectSceneName = "LevelSelect";
    [Tooltip("Only used when there is no level select scene: cutscene shown when Play is pressed")]
    public string introSceneName = "Intro";

    [Header("Texts")]
    public string gameTitle = "PROJECT BALL";
    public string subtitle = "SLASH  -  GORE  -  FUN";

    [Header("Scrolling background (use a SEAMLESS texture)")]
    [Tooltip("Empty = a default seamless pattern is generated")]
    public Texture2D backgroundTexture;
    [Tooltip("Texture repeats per second. Example (0.05, 0.03) = slow diagonal scroll")]
    public Vector2 scrollSpeed = new Vector2(0.05f, 0.03f);
    [Tooltip("How many tiles fit across the screen")]
    public float tileCount = 4f;

    [Header("Look (your own design is never moved or recoloured)")]
    [Tooltip("Camera background = pure white (Portal style). Turn off to use your own camera colour")]
    public bool pureWhiteBackground = true;
    [Tooltip("Title gently pulses. Turn off for a still title")]
    public bool pulseTitle = true;

    [Header("Default UI (built automatically when empty)")]
    public bool autoBuildUI = true;
    public Text titleText;
    public Button playButton;
    public Button quitButton;
    public Button settingsButton;
    public Text bestText;

    // The scene that is first in Build Settings is the main menu (Tools > Ball > Choose Main Menu Scene)
    public static string MenuSceneName(string fallback = "MainMenu")
    {
        if (SceneManager.sceneCountInBuildSettings > 0)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(0);
            if (!string.IsNullOrEmpty(path)) return System.IO.Path.GetFileNameWithoutExtension(path);
        }
        return fallback;
    }

    private SettingsPanel settingsPanel;
    private static readonly Vector2 ButtonSize = new Vector2(520, 120);
    private static readonly Color SettingsColor = new Color(0.25f, 0.4f, 0.7f, 1f);

    private void Awake()
    {
        Time.timeScale = 1f;
        if (pureWhiteBackground)
        {
            var cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.white; }
        }
        AudioManager.Instance.PlayBgm();   // the menu has its own music
        if (autoBuildUI && playButton == null) BuildDefaultUI(true);
        EnsureSettingsButton();
    }

    private void Start()
    {
        RefreshBest();
    }

    // Uses the Settings button you placed in the scene (child named "Settings Button").
    // Only if there is none, one is added under Play. Your Play / Quit positions are never changed.
    private void EnsureSettingsButton()
    {
        if (settingsButton != null || playButton == null) return;

        var existing = playButton.transform.parent.Find("Settings Button");
        if (existing != null)
        {
            settingsButton = existing.GetComponent<Button>();
            if (settingsButton != null) { settingsButton.onClick.AddListener(OnSettingsClicked); return; }
        }

        var playRt = (RectTransform)playButton.transform;
        settingsButton = UIBuilder.MakeButton(playRt.parent, "Settings Button", "SETTINGS", playRt.anchorMin,
            Vector2.zero, playRt.sizeDelta, SettingsColor);
        ((RectTransform)settingsButton.transform).anchoredPosition = playRt.anchoredPosition + new Vector2(0, -135);
        settingsButton.onClick.AddListener(OnSettingsClicked);
    }

    private void Update()
    {
        if (pulseTitle && titleText != null)
        {
            float s = 1f + 0.025f * Mathf.Sin(Time.unscaledTime * 2.2f);
            titleText.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }

    // Creates the default menu UI. wireListeners = false when called from the editor tool
    // (the tool adds persistent listeners instead).
    public void BuildDefaultUI(bool wireListeners = true)
    {
        var old = transform.Find(CanvasName);
        if (old != null)
        {
            if (Application.isPlaying) Destroy(old.gameObject);
            else DestroyImmediate(old.gameObject);
        }

        var canvasGO = new GameObject(CanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGO.transform;

        // 1) Scrolling background
        var bgRt = UIBuilder.NewRect("Scrolling Background", root);
        UIBuilder.Stretch(bgRt);
        var raw = bgRt.gameObject.AddComponent<RawImage>();
        raw.texture = backgroundTexture != null ? backgroundTexture : ProceduralSprites.SeamlessTexture();
        raw.raycastTarget = false;
        var scroll = bgRt.gameObject.AddComponent<ScrollingBackground>();
        scroll.scrollSpeed = scrollSpeed;
        scroll.tilesAcross = tileCount;

        // 2) Dark overlay so the text is easy to read
        var dimRt = UIBuilder.NewRect("Dim", root);
        UIBuilder.Stretch(dimRt);
        var dim = dimRt.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.35f);
        dim.raycastTarget = false;

        // 3) Title
        var center = new Vector2(0.5f, 0.5f);
        titleText = UIBuilder.MakeText(root, "Title", gameTitle, 170, TextAnchor.MiddleCenter,
            center, new Vector2(0, 260), new Vector2(1600, 240));
        titleText.color = new Color(0.95f, 0.15f, 0.15f);
        var sub = UIBuilder.MakeText(root, "Subtitle", subtitle, 54, TextAnchor.MiddleCenter,
            center, new Vector2(0, 120), new Vector2(1200, 80));
        sub.color = new Color(1f, 0.9f, 0.85f);

        // 4) Buttons
        playButton = UIBuilder.MakeButton(root, "Play Button", "PLAY", center,
            new Vector2(0, -20), ButtonSize, new Color(0.2f, 0.65f, 0.3f, 1f));
        settingsButton = UIBuilder.MakeButton(root, "Settings Button", "SETTINGS", center,
            new Vector2(0, -155), ButtonSize, SettingsColor);
        quitButton = UIBuilder.MakeButton(root, "Quit Button", "QUIT", center,
            new Vector2(0, -290), ButtonSize, new Color(0.75f, 0.2f, 0.2f, 1f));

        // 5) Best record
        bestText = UIBuilder.MakeText(root, "Best Text", "", 46, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1400, 70));

        if (wireListeners)
        {
            playButton.onClick.AddListener(OnPlayClicked);
            settingsButton.onClick.AddListener(OnSettingsClicked);
            quitButton.onClick.AddListener(OnQuitClicked);
        }

        UIBuilder.EnsureEventSystem();
        RefreshBest();
    }

    // progress summary over all levels (empty until the first level is passed)
    private void RefreshBest()
    {
        if (bestText == null) return;
        int cleared = LevelProgress.ClearedCount();
        if (cleared == 0) { bestText.text = ""; return; }
        bestText.text = "CLEARED   " + cleared + " / " + LevelProgress.Count
                        + "      STARS   " + LevelProgress.TotalStars() + " / " + (LevelProgress.Count * 3);
    }

    // ---- hook to Button.onClick ----
    public void OnPlayClicked()
    {
        Time.timeScale = 1f;
        AudioManager.Instance.PlayClick();

        if (!string.IsNullOrEmpty(levelSelectSceneName) && Application.CanStreamedLevelBeLoaded(levelSelectSceneName))
        {
            SceneManager.LoadScene(levelSelectSceneName);
            return;
        }

        // no level select scene in Build Settings -> old behaviour
        bool hasIntro = !string.IsNullOrEmpty(introSceneName) && Application.CanStreamedLevelBeLoaded(introSceneName);
        SceneManager.LoadScene(hasIntro ? introSceneName : levelSceneName);
    }

    public void OnSettingsClicked()
    {
        AudioManager.Instance.PlayClick();
        if (settingsPanel == null)
        {
            var canvas = (settingsButton != null ? settingsButton : playButton).GetComponentInParent<Canvas>();
            if (canvas == null) return;
            settingsPanel = SettingsPanel.Create(canvas.rootCanvas.transform);
            settingsPanel.onProgressReset = RefreshBest;
        }
        settingsPanel.Open();
    }

    public void OnQuitClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
