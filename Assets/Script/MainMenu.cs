using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Main menu: scrolling seamless background + Play / Quit.
// Easy use:
//   - Open the scene "MainMenu" and press Play  (the default UI builds itself), or
//   - Add an empty GameObject with this script to any scene, or
//   - Tools > Ball > Create Main Menu UI in Current Scene  (spawns real, editable UI objects)
public class MainMenu : MonoBehaviour
{
    private const string CanvasName = "Main Menu Canvas";

    [Header("Scenes")]
    public string levelSceneName = "Level01";
    [Tooltip("Cutscene scene shown when Play is pressed. Empty (or not in Build Settings) = go straight to the level")]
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

    [Header("Default UI (built automatically when empty)")]
    public bool autoBuildUI = true;
    public Text titleText;
    public Button playButton;
    public Button quitButton;
    public Text bestText;

    private void Awake()
    {
        Time.timeScale = 1f;
        if (autoBuildUI && playButton == null) BuildDefaultUI(true);
    }

    private void Start()
    {
        RefreshBest();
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
            new Vector2(0, -40), new Vector2(520, 140), new Color(0.2f, 0.65f, 0.3f, 1f));
        quitButton = UIBuilder.MakeButton(root, "Quit Button", "QUIT", center,
            new Vector2(0, -210), new Vector2(520, 140), new Color(0.75f, 0.2f, 0.2f, 1f));

        // 5) Best record
        bestText = UIBuilder.MakeText(root, "Best Text", "", 46, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0, 90), new Vector2(1400, 70));

        if (wireListeners)
        {
            playButton.onClick.AddListener(OnPlayClicked);
            quitButton.onClick.AddListener(OnQuitClicked);
        }

        UIBuilder.EnsureEventSystem();
        RefreshBest();
    }

    private void RefreshBest()
    {
        if (bestText == null) return;
        float t = Gamemanager.GetBestTime(levelSceneName);
        if (t < 0f) { bestText.text = ""; return; }
        bestText.text = "BEST   " + Gamemanager.GetBestStars(levelSceneName) + " / 3 stars   "
                        + Gamemanager.FormatTime(t);
    }

    // ---- hook to Button.onClick ----
    public void OnPlayClicked()
    {
        Time.timeScale = 1f;
        bool hasIntro = !string.IsNullOrEmpty(introSceneName) && Application.CanStreamedLevelBeLoaded(introSceneName);
        SceneManager.LoadScene(hasIntro ? introSceneName : levelSceneName);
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
