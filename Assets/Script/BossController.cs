using System.Collections;
using UnityEngine;
using UnityEngine.Events;

// Runs the boss encounter:
//   player walks to the middle (hitbox calls BeginEncounter) -> controls freeze -> black borders slide in
//   -> boss trash talk (with its own portrait) -> boss explains its attacks -> borders leave, health bar shows,
//   hands start attacking -> both hands destroyed = win.
// Hook BeginEncounter() to the "On Enter" event of a TriggerEvent2D placed in the middle of the room.
public class BossController : MonoBehaviour
{
    [Header("Hands")]
    public BossHand leftHand;
    public BossHand rightHand;

    [Header("Projectiles")]
    [Tooltip("Bullet picture for both hands (a hand's own sprite wins). Empty = glowing circle")]
    public Sprite projectileSprite;

    [Header("Boss")]
    public string bossName = "THE HANDS";
    [Tooltip("Boss face shown in the dialogue box")]
    public Sprite portrait;
    [Tooltip("Optional body that floats up and down")]
    public Transform body;
    public float bodyBobAmount = 0.25f;

    [Header("Dialogue")]
    [Tooltip("The boss's own dialogue box, built in the scene so you can restyle it in the viewport " +
             "(Tools > Ball > Boss > Create Editable Boss Dialogue Canvas). Empty = the shared dialogue box.")]
    public DialogueManager dialogueUI;
    public DialogueLine[] Dialogue;

    [Header("Timing")]
    public float barsTime = 0.9f;
    [Tooltip("Seconds between the death of the last hand and the win screen")]
    public float winDelay = 2.5f;

    [Header("Events")]
    public UnityEvent onEncounterStart;
    public UnityEvent onFightStart;
    public UnityEvent onBossDefeated;

    private BossHealthBar healthBar;
    private bool started, defeated;
    private Vector3 bodyStart;

    private void Reset()
    {
        Dialogue = DefaultDialogue();
    }

    private void Awake()
    {
        if (Dialogue == null || Dialogue.Length == 0) Dialogue = DefaultDialogue();
        if (body != null) bodyStart = body.position;
    }

    private void Start()
    {
        if (projectileSprite != null)
        {
            if (leftHand != null && leftHand.projectileSprite == null) leftHand.projectileSprite = projectileSprite;
            if (rightHand != null && rightHand.projectileSprite == null) rightHand.projectileSprite = projectileSprite;
        }
        if (leftHand != null) leftHand.Died += OnHandDied;
        if (rightHand != null) rightHand.Died += OnHandDied;
        healthBar = BossHealthBar.Create(bossName, leftHand, rightHand);
    }

    private void Update()
    {
        if (body != null && !defeated)
            body.position = bodyStart + Vector3.up * (Mathf.Sin(Time.time * 1.5f) * bodyBobAmount);
    }

    // ---------------------------------------------------------------- encounter
    public void BeginEncounter()
    {
        if (started) return;
        started = true;
        StartCoroutine(Encounter());
    }

    private IEnumerator Encounter()
    {
        onEncounterStart.Invoke();
        AudioManager.Instance.PlayBossIntro();

        // 1) freeze the player and slide the black borders in
        Player.InputLocked = true;
        CinematicBars.Show(true, barsTime);
        yield return new WaitForSecondsRealtime(barsTime + 0.2f);

        // 2) trash talk, then explanation (player stays frozen between the two)
        var dialogue = dialogueUI != null ? dialogueUI : DialogueManager.Instance;
        dialogue.Play(WithPortrait(Dialogue), true, 0f, null, false);
        yield return dialogue.WaitUntilClosed();

        // 3) borders out, health bar in, fight!
        CinematicBars.Show(false, barsTime);
        yield return new WaitForSecondsRealtime(barsTime);
        yield return null;                 // one frame so the closing key press is not read as a jump
        Player.InputLocked = false;

        healthBar.Show(true);
        if (leftHand != null) leftHand.Activate(0.5f);
        if (rightHand != null) rightHand.Activate(2.5f);   // hands attack in turns
        onFightStart.Invoke();
    }

    private DialogueLine[] WithPortrait(DialogueLine[] lines)
    {
        foreach (var l in lines)
        {
            if (string.IsNullOrEmpty(l.speaker)) l.speaker = bossName;
            if (l.portrait == null) l.portrait = portrait;
        }
        return lines;
    }

    // ---------------------------------------------------------------- win
    private void OnHandDied(BossHand hand)
    {
        BossHand other = hand == leftHand ? rightHand : leftHand;
        bool otherAlive = other != null && !other.IsDead;
        if (otherAlive) { other.Enrage(); return; }
        if (!defeated) StartCoroutine(Defeat());
    }

    private IEnumerator Defeat()
    {
        defeated = true;
        healthBar.Show(false);
        onBossDefeated.Invoke();

        // a few explosions on the body
        for (int i = 0; i < 4; i++)
        {
            if (body != null) SpawnBlood(body.position + (Vector3)(Random.insideUnitCircle * 1.2f));
            CameraShake.Shake(0.3f, 0.25f);
            AudioManager.Instance.PlayExplosion();
            yield return new WaitForSeconds(0.35f);
        }
        if (body != null) body.gameObject.SetActive(false);

        yield return new WaitForSeconds(Mathf.Max(0f, winDelay - 1.4f));
        if (Gamemanager.instance != null) Gamemanager.instance.Win();
    }

    private static void SpawnBlood(Vector3 pos)
    {
        var gm = Gamemanager.instance;
        if (gm == null || gm.VFX == null || gm.VFX.Length == 0 || gm.VFX[0] == null) return;
        Instantiate(gm.VFX[0], pos, Quaternion.identity);
    }

    // ---------------------------------------------------------------- default texts (edit them in the Inspector)
    private static DialogueLine[] DefaultDialogue()
    {
        return new[]
        {
            new DialogueLine { text = "Well, well... a little ball rolled into MY room." },
            new DialogueLine { text = "Did you really think you could roll past us? Adorable." },
            new DialogueLine { text = "I have squashed tougher balls than you. Rubber ones. Steel ones. Funny ones." },
        };
    }

    private static DialogueLine[] DefaultAttackTalk()
    {
        return new[]
        {
            new DialogueLine { text = "My hands shoot waves of energy that sway up and down. Try to dodge them!" },
            new DialogueLine { text = "After every attack my hands get tired and come down low." },
            new DialogueLine { text = "Jump on them, dash into them or slam them. If you dare." },
            new DialogueLine { text = "Now... let's make a mess!" },
        };
    }
}
