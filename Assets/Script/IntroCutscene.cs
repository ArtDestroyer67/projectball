using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public class IntroSlide
{
    [Tooltip("Optional picture shown above the text")]
    public Sprite image;
    [TextArea(2, 6)] public string text;
    [Tooltip("Seconds to wait after the text is fully typed")]
    public float holdTime = 1.5f;
}

// Intro cutscene (Undertale style): black screen, a picture, typed story text.
// Press JUMP (Space) to skip. Put it in its own scene (Tools > Ball > Create Intro Cutscene Scene).
// MainMenu loads that scene when Play is pressed, then this loads nextSceneName.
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

    [Header("Texts")]
    public string skipHint = "PRESS SPACE TO SKIP";

    private CanvasGroup slideGroup, fadeGroup;
    private Image slideImage;
    private Text storyText;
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

        BuildUI();
        startTime = Time.unscaledTime;
        runRoutine = StartCoroutine(Run());
    }

    private void Update()
    {
        if (leaving || Time.unscaledTime - startTime < skipLockTime) return;
        if (!GameInput.JumpPressed()) return;
        if (runRoutine != null) StopCoroutine(runRoutine);   // stop the story, then fade out
        StartCoroutine(Leave());
    }

    private IEnumerator Run()
    {
        yield return Fade(fadeGroup, 1f, 0f, fadeTime);   // black -> visible

        foreach (var slide in slides)
        {
            slideImage.sprite = slide.image;
            slideImage.enabled = slide.image != null;
            storyText.text = "";
            yield return Fade(slideGroup, 0f, 1f, fadeTime);

            string full = slide.text ?? "";
            float visible = 0f;
            int shown = 0;
            while (shown < full.Length)
            {
                visible += charsPerSecond * Time.unscaledDeltaTime;
                int count = Mathf.Min(full.Length, (int)visible);
                if (count != shown)
                {
                    shown = count;
                    storyText.text = full.Substring(0, count);
                    if (typeSound != null && count % 2 == 0) sfx.PlayOneShot(typeSound, 0.5f);
                }
                yield return null;
            }

            yield return new WaitForSecondsRealtime(slide.holdTime);
            yield return Fade(slideGroup, 1f, 0f, fadeTime);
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

    // ---------------------------------------------------------------- UI
    private void BuildUI()
    {
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        if (music != null)
        {
            var m = gameObject.AddComponent<AudioSource>();
            m.clip = music;
            m.loop = true;
            m.Play();
        }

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

        // slide = picture + text, faded together
        var slideRt = UIBuilder.NewRect("Slide", root);
        UIBuilder.Stretch(slideRt);
        slideGroup = slideRt.gameObject.AddComponent<CanvasGroup>();
        slideGroup.alpha = 0f;

        slideImage = UIBuilder.MakeImage(slideRt, "Picture", null, new Vector2(0.5f, 0.5f),
            new Vector2(0f, 130f), new Vector2(900f, 560f));

        storyText = UIBuilder.MakeText(slideRt, "Story", "", 52, TextAnchor.UpperCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0f, -300f), new Vector2(1500f, 260f));
        storyText.horizontalOverflow = HorizontalWrapMode.Wrap;
        storyText.verticalOverflow = VerticalWrapMode.Truncate;
        storyText.supportRichText = false;

        var hint = UIBuilder.MakeText(root, "Skip Hint", skipHint, 32, TextAnchor.LowerRight,
            new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(700f, 60f));
        hint.rectTransform.pivot = new Vector2(1f, 0f);
        hint.color = new Color(1f, 1f, 1f, 0.45f);

        // full black cover used for fading in / out
        var cover = UIBuilder.NewRect("Fade", root);
        UIBuilder.Stretch(cover);
        var coverImg = cover.gameObject.AddComponent<Image>();
        coverImg.color = Color.black;
        coverImg.raycastTarget = false;
        fadeGroup = cover.gameObject.AddComponent<CanvasGroup>();
        fadeGroup.alpha = 1f;
    }
}
