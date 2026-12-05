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

    [Header("Canvas (objects in the scene)")]
    public CanvasGroup slideGroup;
    public CanvasGroup fadeGroup;
    public Image slideImage;
    public TMP_Text storyText;
    public TMP_Text hintText;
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
            Debug.LogError("[IntroCutscene] Canvas references are missing in this scene.");
            enabled = false;
            return;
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
                    if (count % 2 == 0 && typeSound != null) sfx.PlayOneShot(typeSound, 0.35f * GameSettings.Master * GameSettings.Sfx);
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
            AudioManager.Instance.StopBgm();
            var m = gameObject.AddComponent<AudioSource>();
            m.clip = music;
            m.loop = true;
            m.volume = GameSettings.Master * GameSettings.Music;
            m.Play();
        }
    }
}
