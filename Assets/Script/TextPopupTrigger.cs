using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class TextPopupTrigger : MonoBehaviour
{
    public enum Mode { Show, Hide }

    public Mode mode = Mode.Show;

    [Header("Text (Show)")]
    [TextArea(2, 5)] public string message = "Welcome! Use A / D to move and SPACE to jump.\nPress CTRL in the air to slam the ground!";
    public PopupPosition position = PopupPosition.Bottom;
    [Tooltip("Extra offset from the position above (pixels on a 1920x1080 screen)")]
    public Vector2 offset;
    public int textSize = 56;
    public Color textColor = Color.white;
    [Tooltip("Letters appear one by one")]
    public bool typewriter = true;
    [Tooltip("Typing speed (letters per second)")]
    public float charsPerSecond = 35f;

    [Header("Popup id")]
    [Tooltip("Show: name of this text (same id = replaces the old text).  Hide: which text to hide. Empty on Hide = hide ALL texts")]
    public string popupId = "";
    [Tooltip("Seconds the text takes to fade in / fade out")]
    public float fadeTime = 0.35f;

    [Header("Trigger")]
    public string requiredTag = "Player";
    [Tooltip("After the first time this hitbox does nothing anymore")]
    public bool triggerOnce;

    private bool used;

    private void Reset()
    {
        var c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(requiredTag)) return;
        if (triggerOnce && used) return;
        used = true;

        if (mode == Mode.Show) Show(); else Hide();
    }

    public void Show()
    {
        var manager = TextPopupManager.Instance;
        if (manager == null) return;
        manager.Show(popupId, message, position, offset, textSize, textColor, fadeTime, typewriter, charsPerSecond);
    }

    public void Hide()
    {
        var manager = TextPopupManager.Instance;
        if (manager == null) return;
        manager.Hide(popupId, fadeTime);
    }

    public void ResetTrigger() { used = false; }

    private void OnDrawGizmos()
    {
        var c = GetComponent<Collider2D>();
        if (c == null) return;
        Gizmos.color = mode == Mode.Show ? new Color(0.3f, 0.8f, 1f, 0.9f)
                                         : new Color(1f, 0.35f, 0.35f, 0.9f);
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
