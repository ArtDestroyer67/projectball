using UnityEngine;
using UnityEngine.Events;

// Holds a conversation. Call Play() from anything: a TriggerEvent2D hitbox (onEnter), a button, a boss...
// Tutorial setup: hitbox object = TriggerEvent2D + DialogueTrigger, then drag the DialogueTrigger
// into the "On Enter" event and pick DialogueTrigger > Play.
public class DialogueTrigger : MonoBehaviour
{
    public DialogueLine[] lines;
    [Tooltip("Can only be shown one time")]
    public bool playOnce = true;
    [Tooltip("Freeze the player while the dialogue is open")]
    public bool lockPlayer = true;
    [Tooltip("0 = press a key to continue. > 0 = every line closes by itself after this many seconds")]
    public float autoAdvanceDelay;
    public UnityEvent onFinished;

    private bool played;

    public void Play()
    {
        if (played && playOnce) return;
        if (lines == null || lines.Length == 0) return;

        bool started = DialogueManager.Instance.Play(lines, lockPlayer, autoAdvanceDelay, () => onFinished.Invoke());
        if (started) played = true;
    }
}
