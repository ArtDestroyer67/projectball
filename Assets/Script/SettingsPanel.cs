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

    private Slider masterSlider, musicSlider, sfxSlider;
    private Text masterValue, musicValue, sfxValue;
    private Text fullscreenLabel, resetLabel;
    private Button closeButton;
    private bool resetArmed;
    private float resetArmedUntil;
    private float lastPreview;

    public bool IsOpen { get { return gameObject.activeSelf; } }

    public static SettingsPanel Create(Transform canvasRoot)
    {
        var rt = UIBuilder.NewRect("Settings Panel", canvasRoot);
        UIBuilder.Stretch(rt);
        var panel = rt.gameObject.AddComponent<SettingsPanel>();
        panel.Build();
        rt.gameObject.SetActive(false);
        return panel;
    }

    public void Open()
    {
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
    private void Build()
    {
        var center = new Vector2(0.5f, 0.5f);
        var root = (RectTransform)transform;

        // dark overlay (also blocks clicks on the menu behind)
        var dimRt = UIBuilder.NewRect("Dim", root);
        UIBuilder.Stretch(dimRt);
        var dim = dimRt.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.78f);

        // window
        var boxRt = UIBuilder.NewRect("Window", root);
        boxRt.anchorMin = boxRt.anchorMax = boxRt.pivot = center;
        boxRt.anchoredPosition = Vector2.zero;
        boxRt.sizeDelta = new Vector2(1000, 980);
        var box = boxRt.gameObject.AddComponent<Image>();
        box.color = new Color(0.11f, 0.08f, 0.1f, 0.98f);
        var outline = boxRt.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.85f, 0.15f, 0.15f, 1f);
        outline.effectDistance = new Vector2(4, -4);

        var title = UIBuilder.MakeText(boxRt, "Title", "SETTINGS", 90, TextAnchor.MiddleCenter,
            center, new Vector2(0, 395), new Vector2(800, 120));
        title.color = new Color(0.95f, 0.2f, 0.2f);

        masterSlider = MakeRow(boxRt, "Master", "MASTER", 235, out masterValue, v => { GameSettings.Master = v; Refresh(); Preview(); });
        musicSlider  = MakeRow(boxRt, "Music",  "MUSIC",  105, out musicValue,  v => { GameSettings.Music = v;  Refresh(); });
        sfxSlider    = MakeRow(boxRt, "Sfx",    "SFX",    -25, out sfxValue,    v => { GameSettings.Sfx = v;    Refresh(); Preview(); });

        var fs = UIBuilder.MakeButton(boxRt, "Fullscreen Button", "", center, new Vector2(0, -145),
            new Vector2(640, 100), new Color(0.25f, 0.4f, 0.7f, 1f));
        fullscreenLabel = fs.GetComponentInChildren<Text>();
        fs.onClick.AddListener(() =>
        {
            AudioManager.Instance.PlayClick();
            GameSettings.Fullscreen = !GameSettings.Fullscreen;
            Refresh();
        });

        var reset = UIBuilder.MakeButton(boxRt, "Reset Progress Button", "", center, new Vector2(0, -260),
            new Vector2(640, 100), new Color(0.6f, 0.18f, 0.18f, 1f));
        resetLabel = reset.GetComponentInChildren<Text>();
        reset.onClick.AddListener(OnResetClicked);

        closeButton = UIBuilder.MakeButton(boxRt, "Close Button", "CLOSE", center, new Vector2(0, -380),
            new Vector2(640, 100), new Color(0.2f, 0.65f, 0.3f, 1f));
        closeButton.onClick.AddListener(() => { AudioManager.Instance.PlayClick(); Close(); });
    }

    private Slider MakeRow(Transform parent, string id, string label, float y, out Text valueText,
        UnityEngine.Events.UnityAction<float> onChanged)
    {
        var center = new Vector2(0.5f, 0.5f);
        var l = UIBuilder.MakeText(parent, id + " Label", label, 48, TextAnchor.MiddleLeft,
            center, new Vector2(-330, y), new Vector2(300, 80));
        l.color = new Color(1f, 0.9f, 0.85f);

        var slider = MakeSlider(parent, id + " Slider", new Vector2(60, y), new Vector2(420, 60));
        valueText = UIBuilder.MakeText(parent, id + " Value", "100%", 44, TextAnchor.MiddleRight,
            center, new Vector2(360, y), new Vector2(150, 80));
        slider.onValueChanged.AddListener(onChanged);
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
        bg.color = new Color(0.25f, 0.22f, 0.25f, 1f);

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
        fill.color = new Color(0.9f, 0.2f, 0.2f, 1f);

        var slideRt = UIBuilder.NewRect("Handle Slide Area", rt);
        UIBuilder.Stretch(slideRt);
        slideRt.offsetMin = new Vector2(8f, 0f);
        slideRt.offsetMax = new Vector2(-8f, 0f);
        var handleRt = UIBuilder.NewRect("Handle", slideRt);
        handleRt.anchorMin = Vector2.zero;
        handleRt.anchorMax = new Vector2(0f, 1f);
        handleRt.sizeDelta = new Vector2(32f, 0f);
        var handle = handleRt.gameObject.AddComponent<Image>();
        handle.color = Color.white;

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
        if (masterSlider == null) return;
        masterSlider.SetValueWithoutNotify(GameSettings.Master);
        musicSlider.SetValueWithoutNotify(GameSettings.Music);
        sfxSlider.SetValueWithoutNotify(GameSettings.Sfx);
        masterValue.text = Mathf.RoundToInt(GameSettings.Master * 100f) + "%";
        musicValue.text = Mathf.RoundToInt(GameSettings.Music * 100f) + "%";
        sfxValue.text = Mathf.RoundToInt(GameSettings.Sfx * 100f) + "%";
        fullscreenLabel.text = "FULLSCREEN:  " + (GameSettings.Fullscreen ? "ON" : "OFF");
        resetLabel.text = resetArmed ? "PRESS AGAIN TO CONFIRM" : "RESET PROGRESS";
        resetLabel.fontSize = resetArmed ? 38 : 40;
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
        resetLabel.text = "PROGRESS RESET";
        if (onProgressReset != null) onProgressReset();
    }
}
