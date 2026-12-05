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

    [Header("Default UI")]
    [Tooltip("OFF = nothing is generated while the game runs; the menu is exactly what is in the scene (build it once with Tools > Ball > Create Main Menu UI in Current Scene, then edit it)")]
    public bool autoBuildUI = false;
    public Text titleText;
    public Button playButton;
    public Button quitButton;
    public Button settingsButton;
    public Text bestText;

    // The scene first in Build Settings is the main menu (set by Tools > Ball > Create Main Menu UI in Current Scene)
    public static string MenuSceneName(string fallback = "MainMenu")
    {
        if (SceneManager.sceneCountInBuildSettings > 0)
        {
            string path = SceneUtility.GetScenePathByBuildIndex(0);
            if (!string.IsNullOrEmpty(path)) return System.IO.Path.GetFileNameWithoutExtension(path);
        }
        return fallback;
    }

    [Tooltip("Your editable Settings Panel (a normal object under the menu canvas). Empty = found by name, or built when Settings is pressed")]
    public SettingsPanel settingsPanel;
    private static readonly Vector2 ButtonSize = new Vector2(520, 120);
    private static readonly Color SettingsColor = new Color(0.25f, 0.4f, 0.7f, 1f);

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioManager.Instance.PlayBgm();   // the menu has its own music
        if (autoBuildUI && playButton == null) BuildDefaultUI(true);
        EnsureSettingsButton();
    }

    private void Start()
    {
        if (settingsPanel == null && playButton != null)
        {
            var c = playButton.GetComponentInParent<Canvas>();
            if (c != null) settingsPanel = c.rootCanvas.GetComponentInChildren<SettingsPanel>(true);
        }
        if (settingsPanel != null)
        {
            settingsPanel.onProgressReset = RefreshBest;
            settingsPanel.gameObject.SetActive(false);   // you may leave it ticked on while editing
        }
        RefreshBest();
    }

    // Uses the "Settings Button" in the scene. If there is none, one is added under Play.
    // Your own button positions are never changed.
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
        if (titleText != null)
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

        // 1) Pure white background: a real object, select it to change colour / fade it out / delete it
        var bgRt = UIBuilder.NewRect("White Background", root);
        UIBuilder.Stretch(bgRt);
        var bg = bgRt.gameObject.AddComponent<Image>();
        bg.color = Color.white;
        bg.raycastTarget = false;

        // 2) Title (dark thin-looking text on white, Portal style)
        var ink = new Color(0.17f, 0.17f, 0.17f);
        var center = new Vector2(0.5f, 0.5f);
        titleText = UIBuilder.MakeText(root, "Title", gameTitle, 170, TextAnchor.MiddleCenter,
            center, new Vector2(0, 260), new Vector2(1600, 240));
        titleText.color = ink;
        var sub = UIBuilder.MakeText(root, "Subtitle", subtitle, 54, TextAnchor.MiddleCenter,
            center, new Vector2(0, 120), new Vector2(1200, 80));
        sub.color = new Color(0.45f, 0.45f, 0.45f);

        // 3) Buttons: light grey with dark text
        var btnColor = new Color(0.93f, 0.93f, 0.93f, 1f);
        playButton = UIBuilder.MakeButton(root, "Play Button", "PLAY", center, new Vector2(0, -20), ButtonSize, btnColor);
        settingsButton = UIBuilder.MakeButton(root, "Settings Button", "SETTINGS", center, new Vector2(0, -155), ButtonSize, btnColor);
        quitButton = UIBuilder.MakeButton(root, "Quit Button", "QUIT", center, new Vector2(0, -290), ButtonSize, btnColor);

        // 4) Best record
        bestText = UIBuilder.MakeText(root, "Best Text", "", 46, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1400, 70));

        // dark text everywhere, no black drop shadow
        foreach (var t in root.GetComponentsInChildren<Text>(true))
        {
            if (t == titleText || t == sub) { RemoveShadow(t); continue; }
            t.color = ink;
            RemoveShadow(t);
        }

        if (wireListeners)
        {
            playButton.onClick.AddListener(OnPlayClicked);
            settingsButton.onClick.AddListener(OnSettingsClicked);
            quitButton.onClick.AddListener(OnQuitClicked);
        }

        UIBuilder.EnsureEventSystem();
        RefreshBest();
    }

    private static void RemoveShadow(Text t)
    {
        var sh = t.GetComponent<Shadow>();
        if (sh == null) return;
        if (Application.isPlaying) Destroy(sh); else DestroyImmediate(sh);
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
            settingsPanel = canvas.rootCanvas.GetComponentInChildren<SettingsPanel>(true);
            if (settingsPanel == null) settingsPanel = SettingsPanel.Create(canvas.rootCanvas.transform);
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
