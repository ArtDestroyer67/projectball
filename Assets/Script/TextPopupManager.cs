using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum PopupPosition { Bottom, Center, Top }

// Pure-text pop-ups: no box, no portrait, no button press, the game keeps running and the player keeps control.
// A pop-up stays on screen until something hides it (usually a TextPopupTrigger set to "Hide").
// The UI builds itself the first time it is needed, so nothing has to be placed in the scene.
//   TextPopupManager.Instance.Show("id", "Hello");   TextPopupManager.Instance.Hide("id");   HideAll();
public class TextPopupManager : MonoBehaviour
{
    private static TextPopupManager instance;
    public static TextPopupManager Instance
    {
        get
        {
            if (instance == null) instance = FindFirstObjectByType<TextPopupManager>();
            if (instance == null) instance = new GameObject("TextPopupManager").AddComponent<TextPopupManager>();
            return instance;
        }
    }

    public const string DefaultId = "default";

    private class Entry
    {
        public Text text;
        public CanvasGroup group;
        public float target;      // 1 = visible, 0 = hidden
        public float speed = 4f;  // alpha per second
    }

    private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
    private Transform canvasRoot;

    private void Awake()
    {
        if (instance == null) instance = this;
        BuildCanvas();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // Shows (or updates) the pop-up with this id. Using the same id again replaces the old text.
    public void Show(string id, string message, PopupPosition position = PopupPosition.Bottom,
                     Vector2 offset = default(Vector2), int size = 56, Color? color = null, float fadeTime = 0.25f)
    {
        if (string.IsNullOrEmpty(id)) id = DefaultId;
        if (canvasRoot == null) BuildCanvas();

        Vector2 anchor, basePos;
        switch (position)
        {
            case PopupPosition.Top:    anchor = new Vector2(0.5f, 1f);   basePos = new Vector2(0f, -170f); break;
            case PopupPosition.Center: anchor = new Vector2(0.5f, 0.5f); basePos = Vector2.zero; break;
            default:                   anchor = new Vector2(0.5f, 0f);   basePos = new Vector2(0f, 170f); break;
        }

        Entry e;
        if (!entries.TryGetValue(id, out e) || e.text == null)
        {
            var t = UIBuilder.MakeText(canvasRoot, "Popup " + id, message, size, TextAnchor.MiddleCenter,
                anchor, basePos + offset, new Vector2(1600f, 300f));
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.supportRichText = true;
            var outline = t.gameObject.AddComponent<Outline>();   // black edge so pure text stays readable on any background
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(3f, -3f);

            e = new Entry { text = t, group = t.gameObject.AddComponent<CanvasGroup>() };
            e.group.alpha = 0f;
            e.group.blocksRaycasts = false;
            e.group.interactable = false;
            entries[id] = e;
        }

        var rt = e.text.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = basePos + offset;
        e.text.text = message;
        e.text.fontSize = size;
        e.text.color = color ?? Color.white;
        e.speed = 1f / Mathf.Max(0.01f, fadeTime);
        e.target = 1f;
        e.text.gameObject.SetActive(true);
    }

    // Hides one pop-up. Empty id = hide all of them.
    public void Hide(string id = "", float fadeTime = 0.25f)
    {
        if (string.IsNullOrEmpty(id)) { HideAll(fadeTime); return; }
        Entry e;
        if (entries.TryGetValue(id, out e)) FadeOut(e, fadeTime);
    }

    public void HideAll(float fadeTime = 0.25f)
    {
        foreach (var e in entries.Values) FadeOut(e, fadeTime);
    }

    private static void FadeOut(Entry e, float fadeTime)
    {
        e.target = 0f;
        e.speed = 1f / Mathf.Max(0.01f, fadeTime);
    }

    private void Update()
    {
        foreach (var e in entries.Values)
        {
            if (e.text == null) continue;
            e.group.alpha = Mathf.MoveTowards(e.group.alpha, e.target, e.speed * Time.unscaledDeltaTime);
            if (e.target <= 0f && e.group.alpha <= 0f && e.text.gameObject.activeSelf)
                e.text.gameObject.SetActive(false);
        }
    }

    private void BuildCanvas()
    {
        if (canvasRoot != null) return;
        var canvasGO = new GameObject("Text Popup Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;   // below the dialogue box (100)
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        canvasRoot = canvasGO.transform;
    }
}
