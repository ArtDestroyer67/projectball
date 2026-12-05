using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public class IntroSlide
{
    [Tooltip("Optional picture shown above the text. Empty or the same picture as the previous slide = keep it on screen, no fade, only the text changes.")]
    public Sprite image;
    [TextArea(2, 6)] public string text;
    [Tooltip("Seconds to wait after the text is fully typed")]
    public float holdTime = 1.5f;
}

public class IntroCutscene : MonoBehaviour
{
    public string nextSceneName = "Level01";
    public IntroSlide[] slides;

    [Header("Timing")]
    public float charsPerSecond = 28f;
    public float fadeTime = 0.6f;
    [Tooltip("Ignore the skip key for this long (so the click on Play does not skip it)")]
    public float skipLockTime = 0.3f;

    [Header("Audio (optional)")]
    public AudioClip typeSound;
    public AudioClip music;

    [Header("Fade")]
    [Tooltip("ON: fade only when the picture changes. Same picture (or empty) as the previous slide = no fade, only the text changes.")]
    public bool fadeOnlyWithSprite = true;

    [Header("Advance (dialogue style)")]
    [Tooltip("Press Space: 1st press finishes the typing, 2nd press goes to the next slide.")]
    public bool pressToAdvance = true;
    [Tooltip("ON: after the text is done, also continue by itself after the slide's Hold Time. OFF: only advance when the player presses.")]
    public bool autoAdvance = true;
    [Tooltip("Escape skips the whole intro")]
    public bool escapeSkipsAll = true;

    [Header("Texts")]
    public string skipHint = "SPACE: NEXT";

    [Header("Canvas (lives in the scene, move / resize / restyle freely)")]
    [Tooltip("Right-click this component > 'Build Intro Canvas In Scene' to create these. If empty, a fallback canvas is spawned in code at runtime.")]
    public CanvasGroup slideGroup;
    public CanvasGroup fadeGroup;
    public Image slideImage;
    public TMP_Text storyText;
    public TMP_Text hintText;
    [Tooltip("Empty = TMP default font (Build Intro Canvas picks ChakraPetch if found)")]
    public TMP_FontAsset font;

    private AudioSource sfx;
    private float startTime;
    private bool leaving;
    private Coroutine runRoutine;

    private void Reset() { slides = DefaultSlides(); }

    public static IntroSlide[] DefaultSlides()
    {
        return new[]
        {
            new IntroSlide { text = "Long ago, the Hollow Kingdom was a quiet place.", holdTime = 1.5f },
            new IntroSlide { text = "Then THEY came.\nTwo giant hands, hungry for everything that rolls.", holdTime = 1.8f },
            new IntroSlide { text = "Everyone ran away.\nEveryone... except one small ball with a very sharp idea.", holdTime = 1.8f },
            new IntroSlide { text = "Time to roll.", holdTime = 1.5f },
        };
    }

    private void Start()
    {
        Time.timeScale = 1f;
        Player.InputLocked = false;
        if (slides == null || slides.Length == 0) slides = DefaultSlides();

        SetupAudio();
        if (!HasCanvas())
        {
            Debug.LogWarning("[IntroCutscene] No canvas in the scene, spawning one in code. " +
                "Right-click the component > 'Build Intro Canvas In Scene' to make it editable.");
            BuildCanvas();
        }
        slideGroup.alpha = 0f;
        fadeGroup.alpha = 1f;
        startTime = Time.unscaledTime;
        runRoutine = StartCoroutine(Run());
    }

    private bool advanceRequested;

    private void Update()
    {
        if (leaving || Time.unscaledTime - startTime < skipLockTime) return;

        if (escapeSkipsAll && GameInput.EscapePressed())
        {
            if (runRoutine != null) StopCoroutine(runRoutine);
            StartCoroutine(Leave());
            return;
        }
        if (GameInput.JumpPressed() || GameInput.ConfirmPressed()) advanceRequested = true;
    }

    private bool ConsumeAdvance()
    {
        if (!pressToAdvance) { advanceRequested = false; return false; }
        bool r = advanceRequested;
        advanceRequested = false;
        return r;
    }

    private IEnumerator Run()
    {
        yield return Fade(fadeGroup, 1f, 0f, fadeTime);

        Sprite onScreen = null;
        for (int i = 0; i < slides.Length; i++)
        {
            var slide = slides[i];
            var next = i + 1 < slides.Length ? slides[i + 1] : null;

            Sprite pic = slide.image != null ? slide.image : onScreen;
            bool picChanges = pic != onScreen;
            slideImage.sprite = pic;
            slideImage.enabled = pic != null;
            onScreen = pic;
            storyText.text = "";

            string full = slide.text ?? "";

            storyText.text = full;
            storyText.ForceMeshUpdate();
            storyText.maxVisibleCharacters = 0;

            bool fadeIn = !fadeOnlyWithSprite || picChanges;
            if (fadeIn) yield return Fade(slideGroup, slideGroup.alpha, 1f, fadeTime);
            else slideGroup.alpha = 1f;

            float visible = 0f;
            int shown = 0;
            int total = storyText.textInfo.characterCount;
            advanceRequested = false;
            while (shown < total)
            {
                if (ConsumeAdvance()) break;
                visible += charsPerSecond * Time.unscaledDeltaTime;
                int count = Mathf.Min(total, (int)visible);
                if (count != shown)
                {
                    shown = count;
                    storyText.maxVisibleCharacters = count;
                    if (count % 2 == 0) sfx.PlayOneShot(typeSound != null ? typeSound : AudioManager.BlipClip, 0.35f * GameSettings.Master * GameSettings.Sfx);
                }
                yield return null;
            }
            storyText.maxVisibleCharacters = 99999;

            advanceRequested = false;
            float waited = 0f;
            while (!ConsumeAdvance())
            {
                if ((autoAdvance || !pressToAdvance) && waited >= slide.holdTime) break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            advanceRequested = false;
            Sprite nextPic = next == null ? onScreen : (next.image != null ? next.image : onScreen);
            bool fadeOut = !fadeOnlyWithSprite || (next != null && nextPic != onScreen);
            if (fadeOut) yield return Fade(slideGroup, 1f, 0f, fadeTime);

        }

        yield return Leave();
    }

    private IEnumerator Leave()
    {
        if (leaving) yield break;
        leaving = true;
        yield return Fade(fadeGroup, fadeGroup.alpha, 1f, 0.3f);

        if (Application.CanStreamedLevelBeLoaded(nextSceneName)) SceneManager.LoadScene(nextSceneName);
        else Debug.LogError("[IntroCutscene] Scene '" + nextSceneName + "' is not in Build Settings");
    }

    private static IEnumerator Fade(CanvasGroup group, float from, float to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            group.alpha = Mathf.Lerp(from, to, t / time);
            yield return null;
        }
        group.alpha = to;
    }

    private bool HasCanvas() { return slideGroup && fadeGroup && slideImage && storyText; }

    private void SetupAudio()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        if (music != null)
        {
            var m = gameObject.AddComponent<AudioSource>();
            m.clip = music;
            m.loop = true;
            m.volume = GameSettings.Master * GameSettings.Music;
            m.Play();
        }
    }

    private void BuildCanvas()
    {
        var canvasGO = new GameObject("Intro Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGO.transform;

        var bg = UIBuilder.NewRect("Black", root);
        UIBuilder.Stretch(bg);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.color = Color.black;
        bgImg.raycastTarget = false;

        var slideRt = UIBuilder.NewRect("Slide", root);
        UIBuilder.Stretch(slideRt);
        slideGroup = slideRt.gameObject.AddComponent<CanvasGroup>();

        slideImage = UIBuilder.MakeImage(slideRt, "Picture", null, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 130f), new Vector2(900f, 560f));

#if UNITY_EDITOR
        if (font == null) font = UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/ChakraPetch-Regular SDF.asset");
#endif
        storyText = UIBuilder.MakeTMP(slideRt, "Story", "", 52, TextAlignmentOptions.Top,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1500f, 260f), font);
        storyText.textWrappingMode = TextWrappingModes.Normal;
        storyText.overflowMode = TextOverflowModes.Truncate;
        storyText.richText = false;

        hintText = UIBuilder.MakeTMP(root, "Skip Hint", skipHint, 32, TextAlignmentOptions.BottomRight,
            new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(700f, 60f), font);
        hintText.rectTransform.pivot = new Vector2(1f, 0f);
        hintText.color = new Color(1f, 1f, 1f, 0.45f);

        var cover = UIBuilder.NewRect("Fade", root);
        UIBuilder.Stretch(cover);
        var coverImg = cover.gameObject.AddComponent<Image>();
        coverImg.color = Color.black;
        coverImg.raycastTarget = false;
        fadeGroup = cover.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 1f;
    }
}
