using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Settings window: Master / Music / SFX volume, fullscreen, reset progress.
// Built from code on top of any Canvas:   panel = SettingsPanel.Create(canvas.transform);  panel.Open();
// Everything is saved through GameSettings, so it applies to every scene.
public class SettingsPanel : MonoBehaviour
{
    // called after "reset progress" so the screen behind (main menu) can refresh its texts
    public System.Action onProgressReset;

    [Header("Parts (filled in by Tools > Ball > Create Main Menu UI / Create Settings Panel; they are normal scene objects: move, recolour, replace them)")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public Text masterValue, musicValue, sfxValue;
    public Button fullscreenButton;
    public Button resetButton;
    public Button closeButton;

    private Text fullscreenLabel, resetLabel;
    private bool wired;
    private bool resetArmed;
    private float resetArmedUntil;
    private float lastPreview;

    public bool IsOpen { get { return gameObject.activeSelf; } }

    // Builds the panel as REAL child objects (works in the editor too, so you can edit it).
    public static SettingsPanel Create(Transform canvasRoot)
    {
        var rt = UIBuilder.NewRect("Settings Panel", canvasRoot);
        UIBuilder.Stretch(rt);
        var panel = rt.gameObject.AddComponent<SettingsPanel>();
        panel.BuildDefault();
        rt.gameObject.SetActive(false);
        return panel;
    }

    public void Open()
    {
        EnsureWired();
        gameObject.SetActive(true);
        transform.SetAsLastSibling();   // above everything else on the canvas
        resetArmed = false;
        Refresh();
        if (EventSystem.current != null && closeButton != null)
            EventSystem.current.SetSelectedGameObject(closeButton.gameObject);
    }

    public void Close()
    {
        GameSettings.Save();
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (GameInput.EscapePressed()) { AudioManager.Instance.PlayClick(); Close(); return; }
        if (resetArmed && Time.unscaledTime > resetArmedUntil)
        {
            resetArmed = false;
            Refresh();
        }
    }

    // ---------------------------------------------------------------- build
    // Default look: pure white, matching the main menu. Only creates objects; EnsureWired() connects them.
    public void BuildDefault()
    {
        // start clean (also used to rebuild a panel in the editor)
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var child = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(child); else DestroyImmediate(child);
        }

        var center = new Vector2(0.5f, 0.5f);
        var root = (RectTransform)transform;
        var ink = new Color(0.17f, 0.17f, 0.17f);
        var btnColor = new Color(0.93f, 0.93f, 0.93f, 1f);

        // overlay (also blocks clicks on the menu behind)
        var dimRt = UIBuilder.NewRect("Dim", root);
        UIBuilder.Stretch(dimRt);
        var dim = dimRt.gameObject.AddComponent<Image>();
        dim.color = new Color(1f, 1f, 1f, 0.85f);

        // window
        var boxRt = UIBuilder.NewRect("Window", root);
        boxRt.anchorMin = boxRt.anchorMax = boxRt.pivot = center;
        boxRt.anchoredPosition = Vector2.zero;
        boxRt.sizeDelta = new Vector2(1000, 980);
        var box = boxRt.gameObject.AddComponent<Image>();
        box.color = Color.white;
        var outline = boxRt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.17f, 0.17f, 0.17f, 1f);
        outline.effectDistance = new Vector2(3, -3);

        MakeLabel(boxRt, "Title", "SETTINGS", 90, TextAnchor.MiddleCenter, new Vector2(0, 395), new Vector2(800, 120), ink);

        masterSlider = MakeRow(boxRt, "Master", "MASTER", 235, out masterValue);
        musicSlider  = MakeRow(boxRt, "Music",  "MUSIC",  105, out musicValue);
        sfxSlider    = MakeRow(boxRt, "Sfx",    "SFX",    -25, out sfxValue);

        fullscreenButton = UIBuilder.MakeButton(boxRt, "Fullscreen Button", "FULLSCREEN", center, new Vector2(0, -145), new Vector2(640, 100), btnColor);
        resetButton = UIBuilder.MakeButton(boxRt, "Reset Progress Button", "RESET PROGRESS", center, new Vector2(0, -260), new Vector2(640, 100), btnColor);
        closeButton = UIBuilder.MakeButton(boxRt, "Close Button", "CLOSE", center, new Vector2(0, -380), new Vector2(640, 100), btnColor);

        foreach (var t in boxRt.GetComponentsInChildren<Text>(true))
        {
            t.color = ink;
            var sh = t.GetComponent<Shadow>();
            if (sh != null) { if (Application.isPlaying) Destroy(sh); else DestroyImmediate(sh); }
        }
    }

    // Connects the sliders / buttons (once). Works for a panel built by code and for one you edited in the scene.
    private void EnsureWired()
    {
        if (wired) return;
        wired = true;

        if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => { GameSettings.Master = v; Refresh(); Preview(); });
        if (musicSlider != null)  musicSlider.onValueChanged.AddListener(v => { GameSettings.Music = v; Refresh(); });
        if (sfxSlider != null)    sfxSlider.onValueChanged.AddListener(v => { GameSettings.Sfx = v; Refresh(); Preview(); });

        if (fullscreenButton != null)
        {
            fullscreenLabel = fullscreenButton.GetComponentInChildren<Text>();
            fullscreenButton.onClick.AddListener(() =>
            {
                AudioManager.Instance.PlayClick();
                GameSettings.Fullscreen = !GameSettings.Fullscreen;
                Refresh();
            });
        }
        if (resetButton != null)
        {
            resetLabel = resetButton.GetComponentInChildren<Text>();
            resetButton.onClick.AddListener(OnResetClicked);
        }
        if (closeButton != null)
            closeButton.onClick.AddListener(() => { AudioManager.Instance.PlayClick(); Close(); });
    }

    private static Text MakeLabel(Transform parent, string name, string text, int size, TextAnchor align,
        Vector2 pos, Vector2 sizeDelta, Color color)
    {
        var t = UIBuilder.MakeText(parent, name, text, size, align, new Vector2(0.5f, 0.5f), pos, sizeDelta);
        t.color = color;
        return t;
    }

    private Slider MakeRow(Transform parent, string id, string label, float y, out Text valueText)
    {
        var center = new Vector2(0.5f, 0.5f);
        MakeLabel(parent, id + " Label", label, 48, TextAnchor.MiddleLeft, new Vector2(-330, y), new Vector2(300, 80), new Color(0.17f, 0.17f, 0.17f));

        var slider = MakeSlider(parent, id + " Slider", new Vector2(60, y), new Vector2(420, 60));
        valueText = UIBuilder.MakeText(parent, id + " Value", "100%", 44, TextAnchor.MiddleRight,
            center, new Vector2(360, y), new Vector2(150, 80));
        return slider;
    }

    // plain uGUI slider made from code (background, fill, handle)
    private static Slider MakeSlider(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var rt = UIBuilder.NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var bgRt = UIBuilder.NewRect("Background", rt);
        bgRt.anchorMin = new Vector2(0f, 0.3f);
        bgRt.anchorMax = new Vector2(1f, 0.7f);
        bgRt.offsetMin = bgRt.offsetMax = Vector2.zero;
        var bg = bgRt.gameObject.AddComponent<Image>();
        bg.color = new Color(0.85f, 0.85f, 0.85f, 1f);

        var fillAreaRt = UIBuilder.NewRect("Fill Area", rt);
        fillAreaRt.anchorMin = new Vector2(0f, 0.3f);
        fillAreaRt.anchorMax = new Vector2(1f, 0.7f);
        fillAreaRt.offsetMin = new Vector2(0f, 0f);
        fillAreaRt.offsetMax = new Vector2(-16f, 0f);
        var fillRt = UIBuilder.NewRect("Fill", fillAreaRt);
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = new Vector2(0f, 1f);
        fillRt.sizeDelta = new Vector2(16f, 0f);
        var fill = fillRt.gameObject.AddComponent<Image>();
        fill.color = new Color(0.17f, 0.17f, 0.17f, 1f);

        var slideRt = UIBuilder.NewRect("Handle Slide Area", rt);
        UIBuilder.Stretch(slideRt);
        slideRt.offsetMin = new Vector2(8f, 0f);
        slideRt.offsetMax = new Vector2(-8f, 0f);
        var handleRt = UIBuilder.NewRect("Handle", slideRt);
        handleRt.anchorMin = Vector2.zero;
        handleRt.anchorMax = new Vector2(0f, 1f);
        handleRt.sizeDelta = new Vector2(32f, 0f);
        var handle = handleRt.gameObject.AddComponent<Image>();
        handle.color = new Color(0.17f, 0.17f, 0.17f, 1f);

        var slider = rt.gameObject.AddComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 1f;
        return slider;
    }

    // ---------------------------------------------------------------- logic
    // set the controls from the saved values (without firing the change events)
    private void Refresh()
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(GameSettings.Master);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameSettings.Music);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameSettings.Sfx);
        if (masterValue != null) masterValue.text = Mathf.RoundToInt(GameSettings.Master * 100f) + "%";
        if (musicValue != null) musicValue.text = Mathf.RoundToInt(GameSettings.Music * 100f) + "%";
        if (sfxValue != null) sfxValue.text = Mathf.RoundToInt(GameSettings.Sfx * 100f) + "%";
        if (fullscreenLabel != null) fullscreenLabel.text = "FULLSCREEN:  " + (GameSettings.Fullscreen ? "ON" : "OFF");
        if (resetLabel != null)
        {
            resetLabel.text = resetArmed ? "PRESS AGAIN TO CONFIRM" : "RESET PROGRESS";
            resetLabel.fontSize = resetArmed ? 38 : 40;
        }
    }

    // short click so the player hears the new SFX / master volume
    private void Preview()
    {
        if (Time.unscaledTime - lastPreview < 0.12f) return;
        lastPreview = Time.unscaledTime;
        AudioManager.Instance.PlayClick();
    }

    private void OnResetClicked()
    {
        if (!resetArmed)
        {
            AudioManager.Instance.PlayClick();
            resetArmed = true;
            resetArmedUntil = Time.unscaledTime + 3f;
            Refresh();
            return;
        }
        resetArmed = false;
        LevelProgress.ResetAll();
        AudioManager.Instance.PlayDamage();
        Refresh();
        if (resetLabel != null) resetLabel.text = "PROGRESS RESET";
        if (onProgressReset != null) onProgressReset();
    }
}
