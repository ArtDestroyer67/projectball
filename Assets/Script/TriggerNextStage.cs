using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Next-stage hitbox. Put it on any object with a Collider2D (it becomes a trigger).
// When the Player walks in, a "next stage" button appears on screen. Click it to load the scene
// whose name you typed in "Next Scene Name" (the scene must be in File > Build Settings).
//
// Easy use:
//   1) Create an empty GameObject, add a BoxCollider2D (size it) and this script
//   2) Type the scene name, e.g. Level2
//   3) Press Play, walk into the box -> button shows up
public class TriggerNextStage : MonoBehaviour
{
    [Header("Scene")]
    [Tooltip("Name of the scene to load. Must be added in File > Build Settings")]
    public string nextSceneName = "Level2";

    [Header("Trigger")]
    [Tooltip("Only objects with this tag show the button")]
    public string requiredTag = "Player";
    [Tooltip("Hide the button again when the player walks out of the box")]
    public bool hideOnExit = true;
    [Tooltip("Also allow a key to go to the next stage (None = button only)")]
    public KeyCode hotkey = KeyCode.Return;

    [Header("Button")]
    [Tooltip("Text on the button. {scene} is replaced by the scene name")]
    public string buttonText = "NEXT STAGE  >  {scene}";
    public Color buttonColor = new Color(0.2f, 0.65f, 0.3f, 1f);
    public Vector2 buttonSize = new Vector2(640, 130);
    [Tooltip("Position from the bottom-center of the screen")]
    public Vector2 buttonOffset = new Vector2(0, 160);

    [Header("Your own button (optional)")]
    [Tooltip("Assign a button from your Canvas to use it instead of the auto-built one. It is hidden until the player enters")]
    public Button customButton;

    private const string CanvasName = "Next Stage Canvas";

    private GameObject canvasGO;
    private Button button;
    private int inside;   // the player can have several colliders -> count them
    private bool loading;

    private void Reset()
    {
        var c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
    }

    private void Awake()
    {
        if (customButton != null)
        {
            button = customButton;
            button.gameObject.SetActive(false);
        }
        else
        {
            BuildButton();
        }
        button.onClick.AddListener(GoNext);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(GoNext);
        if (canvasGO != null) Destroy(canvasGO);
    }

    private void OnDisable()
    {
        inside = 0;
        SetButtonVisible(false);
    }

    private void Update()
    {
        if (inside > 0 && hotkey != KeyCode.None && Input.GetKeyDown(hotkey)) GoNext();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(requiredTag)) return;
        inside++;
        if (inside == 1) SetButtonVisible(true);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(requiredTag)) return;
        inside = Mathf.Max(0, inside - 1);
        if (inside == 0 && hideOnExit) SetButtonVisible(false);
    }

    // Can also be hooked to a UnityEvent (for example TriggerEvent2D.onEnter) or any other Button.onClick
    public void GoNext()
    {
        if (loading) return;

        if (string.IsNullOrEmpty(nextSceneName) || !Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogWarning("TriggerNextStage: scene \"" + nextSceneName + "\" is not in Build Settings (File > Build Settings > Add Open Scenes)", this);
            return;
        }

        loading = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }

    private void SetButtonVisible(bool visible)
    {
        if (button != null) button.gameObject.SetActive(visible);
    }

    private void BuildButton()
    {
        canvasGO = new GameObject(CanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        string label = buttonText.Replace("{scene}", nextSceneName);
        button = UIBuilder.MakeTMPButton(canvasGO.transform, "Next Stage Button", label,
            new Vector2(0.5f, 0f), buttonOffset, buttonSize, buttonColor);
        button.gameObject.SetActive(false);

        UIBuilder.EnsureEventSystem();
    }

    private void OnDrawGizmos()
    {
        var c = GetComponent<Collider2D>();
        if (c == null) return;
        Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.9f);
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
