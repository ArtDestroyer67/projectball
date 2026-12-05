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
            return instance;
        }
    }

    [Header("Typing")]
    public float charsPerSecond = 45f;
    [Tooltip("Optional blip sound played while typing. Empty = built-in blip")]
    public AudioClip typeSound;
    [Tooltip("Pitch of the typing blip. Lower = deeper voice (the boss box uses a low one)")]
    [Range(0.3f, 2f)] public float blipPitch = 1f;

    [Header("Scene UI")]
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

    private void Awake()
    {
        if (isDefaultInstance && instance == null) instance = this;
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;

        if (HasSceneUI())
        {
            textLeftWithPortrait = bodyRect.offsetMin.x;
            root.SetActive(false);
        }
        else Debug.LogError("DialogueManager: dialogue box references are missing in this scene.", this);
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

    public bool Play(DialogueLine[] newLines, bool lockPlayerWhileOpen = true, float autoAdvanceDelay = 0f,
                     Action finished = null, bool unlockPlayerWhenDone = true)
    {
        if (IsPlaying || newLines == null || newLines.Length == 0) return false;
        if (!HasSceneUI()) return false;
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();

        lines = newLines;
        index = 0;
        lockPlayer = lockPlayerWhileOpen;
        autoDelay = autoAdvanceDelay;
        unlockWhenDone = unlockPlayerWhenDone;
        onDone = finished;
        IsPlaying = true;
        readyTime = Time.unscaledTime + 0.2f;

        if (lockPlayer) Player.InputLocked = true;
        root.SetActive(true);
        ShowLine();
        return true;
    }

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

        hintText.enabled = !typing && autoDelay <= 0f && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;

        if (Time.unscaledTime < readyTime) return;

        bool advance = GameInput.ConfirmPressed() || (lockPlayer && GameInput.JumpPressed());
        if (!advance) return;

        if (typing)
        {
            shownChars = fullText.Length;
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

    private IEnumerator UnlockNextFrame()
    {
        yield return null;
        if (!IsPlaying) Player.InputLocked = false;
    }
}
