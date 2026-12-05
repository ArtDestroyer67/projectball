using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Generic hitbox. Put it on any object with a Collider2D (it becomes a trigger) and
// hook anything you like to the UnityEvents: open a door, play a dialogue, start the boss...
[RequireComponent(typeof(Collider2D))]
public class TriggerEvent2D : MonoBehaviour
{
    [Tooltip("Only objects with this tag fire the events")]
    public string requiredTag = "Player";
    [Tooltip("After the first time the hitbox does nothing anymore")]
    public bool triggerOnce;
    [Tooltip("Seconds to wait before onEnter is invoked")]
    public float enterDelay;

    public UnityEvent onEnter;
    public UnityEvent onExit;

    private bool used;
    private int inside;   // the player can have several colliders -> count them

    private void Reset()
    {
        var c = GetComponent<Collider2D>();
        if (c != null) c.isTrigger = true;
    }

    private void OnDisable() { inside = 0; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag(requiredTag)) return;
        inside++;
        if (inside != 1 || used) return;

        if (triggerOnce) used = true;
        if (enterDelay > 0f) StartCoroutine(InvokeLater());
        else onEnter.Invoke();
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag(requiredTag)) return;
        inside = Mathf.Max(0, inside - 1);
        if (inside == 0) onExit.Invoke();
    }

    private IEnumerator InvokeLater()
    {
        yield return new WaitForSeconds(enterDelay);
        onEnter.Invoke();
    }

    // Lets you re-arm a "trigger once" hitbox from another event
    public void ResetTrigger() { used = false; }

    private void OnDrawGizmos()
    {
        var c = GetComponent<Collider2D>();
        if (c == null) return;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
        Gizmos.DrawWireCube(c.bounds.center, c.bounds.size);
    }
}
