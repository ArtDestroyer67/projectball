using UnityEngine;
using UnityEngine.Events;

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

        var manager = DialogueManager.Instance;
        if (manager == null) return;
        bool started = manager.Play(lines, lockPlayer, autoAdvanceDelay, () => onFinished.Invoke());
        if (started) played = true;
    }
}
