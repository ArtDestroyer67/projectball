using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class DialogueLine
{
    public string speaker;
    [TextArea(2, 5)] public string text;
    [Tooltip("Optional face shown on the left of the box")]
    public Sprite portrait;
}

// Simple dialogue box (typewriter text + optional portrait). The UI builds itself the first time it is needed,
// so you do not have to put anything in the scene. Use DialogueTrigger or DialogueManager.Instance.Play(...).
public class DialogueManager : MonoBehaviour
{
    private static DialogueManager instance;
    public static DialogueManager Instance
    {
        get
        {
            if (instance == null)
            {
                foreach (var m in FindObjectsByType<DialogueManager>(FindObjectsSortMode.None))
                    if (m.isDefaultInstance) { instance = m; break; }
            }
            if (instance == null) instance = new GameObject("DialogueManager").AddComponent<DialogueManager>();
            return instance;
        }
    }

    [Header("Typing")]
    public float charsPerSecond = 45f;
    [Tooltip("Optional blip sound played while typing. Empty = built-in blip")]
    public AudioClip typeSound;
    [Tooltip("Pitch of the typing blip. Lower = deeper voice (the boss box uses a low one)")]
    [Range(0.3f, 2f)] public float blipPitch = 1f;

    [Header("Look")]
    public int textSize = 44;
    public int nameSize = 40;
    public Color nameColor = new Color(1f, 0.85f, 0.3f);

    [Header("Scene UI (edit it in the Scene / Game view)")]
    [Tooltip("Canvas root of the dialogue box. Build it with Tools > Ball > Create Editable Dialogue Canvas. " +
             "Leave empty and the box is built by code at runtime (old behaviour).")]
    public GameObject root;
    public Text nameText;
    public Text bodyText;
    public Text hintText;
    public Image portraitImage;
    [Tooltip("Rect of the body text. Its left edge is the text start when a portrait is shown.")]
    public RectTransform bodyRect;
    [Tooltip("Left edge of the body text when the line has no portrait")]
    public float textLeftNoPortrait = 50f;

    [Header("Instance")]
    [Tooltip("ON = this is the dialogue box everything uses by default. OFF = only used when something points at it " +
             "directly (e.g. the boss's own dialogue box in BossController).")]
    public bool isDefaultInstance = true;

    public bool IsPlaying { get; private set; }

    private AudioSource audioSource;
    private float textLeftWithPortrait;

    private DialogueLine[] lines;
    private int index;
    private string fullText;
    private float visible;
    private int shownChars;
    private float readyTime;
    private float doneTimer;
    private bool lockPlayer;
    private float autoDelay;
    private bool unlockWhenDone;
    private Action onDone;

    private const float PortraitSize = 240f;

    private void Awake()
    {
        if (isDefaultInstance && instance == null) instance = this;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (HasSceneUI())
        {
            textLeftWithPortrait = bodyRect.offsetMin.x;   // the position you set in the editor
            root.SetActive(false);                         // visible in the editor only, hidden until Play()
        }
        else BuildUI();
    }

    private bool HasSceneUI()
    {
        return root != null && nameText != null && bodyText != null && hintText != null
               && portraitImage != null && bodyRect != null;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        if (IsPlaying && lockPlayer) Player.InputLocked = false;
    }

    // Returns false when a dialogue is already open.
    public bool Play(DialogueLine[] newLines, bool lockPlayerWhileOpen = true, float autoAdvanceDelay = 0f,
                     Action finished = null, bool unlockPlayerWhenDone = true)
    {
        if (IsPlaying || newLines == null || newLines.Length == 0) return false;
        if (root == null) BuildUI();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        lines = newLines;
        index = 0;
        lockPlayer = lockPlayerWhileOpen;
        autoDelay = autoAdvanceDelay;
        unlockWhenDone = unlockPlayerWhenDone;
        onDone = finished;
        IsPlaying = true;
        readyTime = Time.unscaledTime + 0.2f;   // ignore the key press that may have started this

        if (lockPlayer) Player.InputLocked = true;
        root.SetActive(true);
        ShowLine();
        return true;
    }

    // For coroutines:  yield return DialogueManager.Instance.WaitUntilClosed();
    public IEnumerator WaitUntilClosed()
    {
        while (IsPlaying) yield return null;
    }

    private void ShowLine()
    {
        var line = lines[index];
        fullText = line.text ?? "";
        visible = 0f;
        shownChars = 0;
        doneTimer = 0f;
        bodyText.text = "";

        nameText.text = line.speaker ?? "";
        bool hasPortrait = line.portrait != null;
        portraitImage.gameObject.SetActive(hasPortrait);
        portraitImage.sprite = line.portrait;
        bodyRect.offsetMin = new Vector2(hasPortrait ? textLeftWithPortrait : textLeftNoPortrait, bodyRect.offsetMin.y);

        hintText.text = autoDelay > 0f ? "" : ">>";
    }

    private void Update()
    {
        if (!IsPlaying) return;

        // typewriter
        bool typing = shownChars < fullText.Length;
        if (typing)
        {
            visible += charsPerSecond * Time.unscaledDeltaTime;
            int count = Mathf.Min(fullText.Length, (int)visible);
            if (count != shownChars)
            {
                shownChars = count;
                bodyText.text = fullText.Substring(0, count);
                if (count % 2 == 0 && !char.IsWhiteSpace(fullText[count - 1]))
                {
                    audioSource.pitch = blipPitch;
                    audioSource.PlayOneShot(typeSound != null ? typeSound : AudioManager.BlipClip, 0.35f);
                }
            }
        }
        else if (autoDelay > 0f)
        {
            doneTimer += Time.unscaledDeltaTime;
            if (doneTimer >= autoDelay) { NextLine(); return; }
        }

        // blinking ">>" hint when the line is complete
        hintText.enabled = !typing && autoDelay <= 0f && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;

        if (Time.unscaledTime < readyTime) return;

        // Space also advances only when the player is frozen (otherwise it would make the player jump)
        bool advance = GameInput.ConfirmPressed() || (lockPlayer && GameInput.JumpPressed());
        if (!advance) return;

        if (typing)
        {
            shownChars = fullText.Length;       // first press = show the whole line
            bodyText.text = fullText;
        }
        else NextLine();
    }

    private void NextLine()
    {
        index++;
        if (index < lines.Length) { ShowLine(); return; }
        Close();
    }

    private void Close()
    {
        IsPlaying = false;
        root.SetActive(false);
        var callback = onDone;
        onDone = null;
        if (lockPlayer && unlockWhenDone) StartCoroutine(UnlockNextFrame());
        if (callback != null) callback();
    }

    // wait one frame so the key that closed the dialogue is not also read as a jump
    private IEnumerator UnlockNextFrame()
    {
        yield return null;
        if (!IsPlaying) Player.InputLocked = false;
    }

    // ---------------------------------------------------------------- UI
    private void BuildUI()
    {
        if (root != null) return;
        textLeftWithPortrait = PortraitSize + 80f;

        var canvasGO = new GameObject("Dialogue Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        root = canvasGO;

        // white border + black inside (Undertale-like box)
        var border = UIBuilder.NewRect("Box", canvasGO.transform);
        border.anchorMin = new Vector2(0.5f, 0f);
        border.anchorMax = new Vector2(0.5f, 0f);
        border.pivot = new Vector2(0.5f, 0f);
        border.anchoredPosition = new Vector2(0f, 50f);
        border.sizeDelta = new Vector2(1600f, 320f);
        var borderImg = border.gameObject.AddComponent<Image>();
        borderImg.color = Color.white;
        borderImg.raycastTarget = false;

        var inner = UIBuilder.NewRect("Inner", border);
        UIBuilder.Stretch(inner);
        inner.offsetMin = new Vector2(8f, 8f);
        inner.offsetMax = new Vector2(-8f, -8f);
        var innerImg = inner.gameObject.AddComponent<Image>();
        innerImg.color = new Color(0f, 0f, 0f, 0.92f);
        innerImg.raycastTarget = false;

        portraitImage = UIBuilder.MakeImage(inner, "Portrait", null, new Vector2(0f, 0.5f),
            new Vector2(40f + PortraitSize * 0.5f, 0f), new Vector2(PortraitSize, PortraitSize));

        nameText = UIBuilder.MakeText(inner, "Name", "", nameSize, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        nameText.color = nameColor;
        var nameRt = nameText.rectTransform;
        nameRt.anchorMin = new Vector2(0f, 1f);
        nameRt.anchorMax = new Vector2(1f, 1f);
        nameRt.pivot = new Vector2(0f, 1f);
        nameRt.offsetMin = new Vector2(PortraitSize + 80f, -80f);
        nameRt.offsetMax = new Vector2(-40f, -20f);

        bodyText = UIBuilder.MakeText(inner, "Text", "", textSize, TextAnchor.UpperLeft,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        bodyText.verticalOverflow = VerticalWrapMode.Truncate;
        bodyText.supportRichText = false;
        bodyRect = bodyText.rectTransform;
        bodyRect.anchorMin = Vector2.zero;
        bodyRect.anchorMax = Vector2.one;
        bodyRect.offsetMin = new Vector2(50f, 30f);
        bodyRect.offsetMax = new Vector2(-50f, -90f);

        hintText = UIBuilder.MakeText(inner, "Hint", ">>", 44, TextAnchor.LowerRight,
            new Vector2(1f, 0f), new Vector2(-40f, 20f), new Vector2(120f, 60f));
        hintText.rectTransform.pivot = new Vector2(1f, 0f);

        root.SetActive(false);
    }
}
