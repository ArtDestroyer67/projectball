using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Level select screen (scene "LevelSelect"). The UI builds itself when the scene starts.
//   - One card per level in LevelProgress.Scenes
//   - A level is LOCKED until the previous level has been passed (stars + best time are shown once played)
//   - Level 1 plays the Intro cutscene the first time
public class LevelSelect : MonoBehaviour
{
    private const string CanvasName = "Level Select Canvas";

    [Header("Scenes")]
    public string menuSceneName = "MainMenu";
    [Tooltip("Cutscene shown before Level 1 the first time it is played. Empty = never")]
    public string introSceneName = "Intro";

    [Header("Testing")]
    [Tooltip("Unlock every level (for testing). Leave OFF for the real game")]
    public bool unlockAll = false;

    [Header("Scrolling background (use a SEAMLESS texture)")]
    [Tooltip("Empty = a default seamless pattern is generated")]
    public Texture2D backgroundTexture;
    public Vector2 scrollSpeed = new Vector2(0.05f, 0.03f);
    public float tileCount = 4f;

    private static readonly Color CardOpen = new Color(0.2f, 0.55f, 0.3f, 1f);
    private static readonly Color CardCleared = new Color(0.2f, 0.4f, 0.65f, 1f);
    private static readonly Color CardLocked = new Color(0.2f, 0.2f, 0.24f, 1f);
    private static readonly Color StarOn = Color.white;
    private static readonly Color StarOff = new Color(0.28f, 0.28f, 0.3f, 0.9f);

    private Text starsText, messageText;
    private RectTransform pulseCard, firstCard;
    private float messageUntil;
    private bool loading;

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioManager.Instance.PlayBgm();   // makes sure the level select music is running
        Build();
    }

    private void Start()
    {
        // keyboard / gamepad: start on the level the player should play next
        var focus = pulseCard != null ? pulseCard : firstCard;
        if (EventSystem.current != null && focus != null)
            EventSystem.current.SetSelectedGameObject(focus.gameObject);
    }

    private void Update()
    {
        if (pulseCard != null)
        {
            float s = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 3f);
            pulseCard.localScale = new Vector3(s, s, 1f);
        }
        if (messageText != null && messageText.text.Length > 0 && Time.unscaledTime > messageUntil)
            messageText.text = "";
        if (GameInput.EscapePressed()) OnBackClicked();
    }

    public bool IsUnlocked(int index) { return unlockAll || LevelProgress.IsUnlocked(index); }

    // ---------------------------------------------------------------- UI
    private void Build()
    {
        var old = transform.Find(CanvasName);
        if (old != null) Destroy(old.gameObject);

        var canvasGO = new GameObject(CanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGO.transform;

        // background + dim
        var bgRt = UIBuilder.NewRect("Scrolling Background", root);
        UIBuilder.Stretch(bgRt);
        var raw = bgRt.gameObject.AddComponent<RawImage>();
        raw.texture = backgroundTexture != null ? backgroundTexture : ProceduralSprites.SeamlessTexture();
        raw.raycastTarget = false;
        var scroll = bgRt.gameObject.AddComponent<ScrollingBackground>();
        scroll.scrollSpeed = scrollSpeed;
        scroll.tilesAcross = tileCount;

        var dimRt = UIBuilder.NewRect("Dim", root);
        UIBuilder.Stretch(dimRt);
        var dim = dimRt.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.45f);
        dim.raycastTarget = false;

        // header
        var center = new Vector2(0.5f, 0.5f);
        var title = UIBuilder.MakeText(root, "Title", "SELECT LEVEL", 130, TextAnchor.MiddleCenter,
            center, new Vector2(0, 400), new Vector2(1600, 180));
        title.color = new Color(0.95f, 0.15f, 0.15f);
        starsText = UIBuilder.MakeText(root, "Stars Text", "", 50, TextAnchor.MiddleCenter,
            center, new Vector2(0, 290), new Vector2(1200, 70));
        starsText.color = new Color(1f, 0.9f, 0.85f);

        // level cards
        int n = LevelProgress.Count;
        const float spacing = 470f;
        pulseCard = firstCard = null;
        for (int i = 0; i < n; i++)
        {
            float x = (i - (n - 1) * 0.5f) * spacing;
            var card = BuildCard(root, i, new Vector2(x, -20));
            if (firstCard == null) firstCard = card;
            // pulse the first level that is open but not passed yet = "play this one next"
            if (pulseCard == null && IsUnlocked(i) && !LevelProgress.IsCleared(LevelProgress.Scenes[i]))
                pulseCard = card;
        }

        // back + message
        var back = UIBuilder.MakeButton(root, "Back Button", "BACK", Vector2.zero,
            new Vector2(60, 60), new Vector2(300, 110), new Color(0.75f, 0.2f, 0.2f, 1f));
        back.onClick.AddListener(OnBackClicked);

        messageText = UIBuilder.MakeText(root, "Message", "", 52, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0f), new Vector2(0, 120), new Vector2(1500, 80));
        messageText.color = new Color(1f, 0.8f, 0.3f);

        starsText.text = "STARS   " + LevelProgress.TotalStars() + " / " + (LevelProgress.Count * 3);
        UIBuilder.EnsureEventSystem();
    }

    private RectTransform BuildCard(Transform root, int index, Vector2 pos)
    {
        string scene = LevelProgress.Scenes[index];
        bool open = IsUnlocked(index);
        bool cleared = LevelProgress.IsCleared(scene);
        var center = new Vector2(0.5f, 0.5f);

        Color col = !open ? CardLocked : (cleared ? CardCleared : CardOpen);
        var btn = UIBuilder.MakeButton(root, "Level " + (index + 1) + " Card", "", center, pos,
            new Vector2(420, 560), col);
        var rt = (RectTransform)btn.transform;
        int captured = index;
        btn.onClick.AddListener(() => OnLevelClicked(captured));

        var number = UIBuilder.MakeText(rt, "Number", open ? (index + 1).ToString() : "?", 210,
            TextAnchor.MiddleCenter, center, new Vector2(0, 120), new Vector2(380, 260));
        number.color = open ? Color.white : new Color(1f, 1f, 1f, 0.35f);

        var info = UIBuilder.MakeText(rt, "Info", "", 42, TextAnchor.MiddleCenter,
            center, new Vector2(0, -50), new Vector2(380, 110));
        info.horizontalOverflow = HorizontalWrapMode.Wrap;

        if (open)
        {
            float best = Gamemanager.GetBestTime(scene);
            info.text = best >= 0f ? "BEST  " + Gamemanager.FormatTime(best) : "NOT PLAYED";

            int stars = Gamemanager.GetBestStars(scene);
            var star = ProceduralSprites.Star();
            for (int s = 0; s < 3; s++)
            {
                var img = UIBuilder.MakeImage(rt, "Star " + (s + 1), star, center,
                    new Vector2((s - 1) * 95f, -135f), new Vector2(80, 80));
                img.color = s < stars ? StarOn : StarOff;
            }
        }
        else
        {
            info.text = "CLEAR " + LevelProgress.DisplayName(index - 1) + "\nTO UNLOCK";
            info.color = new Color(1f, 1f, 1f, 0.6f);
        }

        var status = UIBuilder.MakeText(rt, "Status", !open ? "LOCKED" : (cleared ? "REPLAY" : "PLAY"), 58,
            TextAnchor.MiddleCenter, center, new Vector2(0, -222), new Vector2(380, 80));
        status.color = !open ? new Color(0.9f, 0.3f, 0.3f) : new Color(1f, 0.95f, 0.5f);
        return rt;
    }

    // ---------------------------------------------------------------- clicks
    public void OnLevelClicked(int index)
    {
        if (loading) return;

        if (!IsUnlocked(index))
        {
            AudioManager.Instance.PlayDamage();
            Say("CLEAR " + LevelProgress.DisplayName(index - 1) + " TO UNLOCK THIS LEVEL");
            return;
        }

        string scene = LevelProgress.Scenes[index];
        bool needIntro = index == 0
                         && PlayerPrefs.GetInt(LevelProgress.IntroSeenKey, 0) == 0
                         && !LevelProgress.IsCleared(scene)
                         && !string.IsNullOrEmpty(introSceneName)
                         && Application.CanStreamedLevelBeLoaded(introSceneName);

        string target = needIntro ? introSceneName : scene;
        if (!Application.CanStreamedLevelBeLoaded(target))
        {
            Say("SCENE \"" + target + "\" IS NOT IN BUILD SETTINGS");
            return;
        }

        AudioManager.Instance.PlayClick();
        if (needIntro)
        {
            PlayerPrefs.SetInt(LevelProgress.IntroSeenKey, 1);
            PlayerPrefs.Save();
        }
        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(target);
    }

    public void OnBackClicked()
    {
        if (loading) return;
        loading = true;
        AudioManager.Instance.PlayClick();
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenu.MenuSceneName(menuSceneName));
    }

    private void Say(string text)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageUntil = Time.unscaledTime + 2.2f;
    }
}
