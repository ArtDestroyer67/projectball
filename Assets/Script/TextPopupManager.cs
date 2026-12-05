using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public enum PopupPosition { Bottom, Center, Top }

public class TextPopupManager : MonoBehaviour
{
    private static TextPopupManager instance;
    public static TextPopupManager Instance
    {
        get
        {
            if (instance == null) instance = FindFirstObjectByType<TextPopupManager>();
            return instance;
        }
    }

    public const string DefaultId = "default";

    private class Entry
    {
        public Text text;
        public CanvasGroup group;
        public float target;
        public float speed = 4f;
        public string full = "";
        public bool typing;
        public float cps;
        public float visible;
        public int shown = -1;
    }

    [System.Serializable]
    public class Slot
    {
        public string id = DefaultId;
        public Text text;
    }

    public List<Slot> slots = new List<Slot>();

    private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();

    private void Awake()
    {
        if (instance == null) instance = this;
        foreach (var slot in slots)
        {
            if (slot.text == null) continue;
            var group = slot.text.GetComponent<CanvasGroup>();
            if (group == null) continue;
            group.alpha = 0f;
            slot.text.gameObject.SetActive(false);
            entries[slot.id] = new Entry { text = slot.text, group = group };
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public void Show(string id, string message, PopupPosition position = PopupPosition.Bottom,
                     Vector2 offset = default(Vector2), int size = 56, Color? color = null, float fadeTime = 0.35f,
                     bool typewriter = true, float charsPerSecond = 35f)
    {
        if (string.IsNullOrEmpty(id)) id = DefaultId;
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
            Debug.LogWarning("TextPopupManager: no text object for id '" + id + "'. Run Tools > Text Popup > Build Popup Texts In Open Scene.");
            return;
        }

        var rt = e.text.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = basePos + offset;
        e.text.fontSize = size;
        e.text.color = color ?? Color.white;
        e.speed = 1f / Mathf.Max(0.01f, fadeTime);

        bool restart = e.full != message || e.target < 1f;
        e.target = 1f;
        e.text.gameObject.SetActive(true);
        if (restart)
        {
            message = message ?? "";
            e.full = message;
            e.cps = Mathf.Max(1f, charsPerSecond);
            e.visible = 0f;
            e.shown = -1;
            e.typing = typewriter && message.Length > 0;
            if (!e.typing) { e.text.text = message; e.shown = message.Length; }
            else SetTyped(e, 0);
        }
    }

    private static void SetTyped(Entry e, int count)
    {
        if (count == e.shown) return;
        e.shown = count;
        if (count >= e.full.Length) { e.text.text = e.full; return; }
        e.text.text = e.full.Substring(0, count) + "<color=#00000000>" + e.full.Substring(count) + "</color>";
    }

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
            if (e.typing && e.target > 0f)
            {
                e.visible += e.cps * Time.unscaledDeltaTime;
                int count = Mathf.Min(e.full.Length, (int)e.visible);
                SetTyped(e, count);
                if (count >= e.full.Length) e.typing = false;
            }
            e.group.alpha = Mathf.MoveTowards(e.group.alpha, e.target, e.speed * Time.unscaledDeltaTime);
            if (e.target <= 0f && e.group.alpha <= 0f && e.text.gameObject.activeSelf)
                e.text.gameObject.SetActive(false);
        }
    }
}
