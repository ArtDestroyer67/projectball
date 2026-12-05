using System;
using System.Collections;
using UnityEngine;

// One hand of the boss. Loop: rise up -> warn (shake + red) -> shoot a pattern -> COOLDOWN (comes down low).
// While it is low the player can jump on it, dash into it or ground-slam it.
// Touching it from the side hurts the player.
[RequireComponent(typeof(Rigidbody2D))]
public class BossHand : MonoBehaviour, IDamageable
{
    public enum Pattern { Spread, Blast, Aimed }

    [Header("Health")]
    public int maxHealth = 6;
    [Tooltip("After a hit the hand cannot be hurt again for this long")]
    public float hitInvincibleTime = 0.5f;

    [Header("Movement")]
    [Tooltip("How high the hand flies above its low position while attacking")]
    public float attackRise = 3.5f;
    public float moveSmooth = 0.25f;
    [Tooltip("In cooldown the low hand slides toward the player, at most this far from its start")]
    public float chaseRange = 3.5f;
    public float chaseSpeed = 2f;
    public float bobAmount = 0.15f;

    [Header("Attack")]
    public Pattern[] patterns = { Pattern.Spread, Pattern.Blast, Pattern.Aimed };
    public float warnTime = 0.6f;
    public float cooldownTime = 4f;
    public int waves = 3;
    public float waveInterval = 0.55f;
    public Vector2 muzzleOffset = new Vector2(0f, -0.4f);
    public int projectileDamage = 1;
    public float projectileSpeed = 6f;
    public float projectileSize = 0.6f;
    public Color projectileColor = new Color(1f, 0.25f, 0.2f, 1f);
    [Tooltip("Optional bullet picture. Empty = glowing circle")]
    public Sprite projectileSprite;
    [Tooltip("Tint the sprite with the projectile color (off = sprite keeps its own colors)")]
    public bool tintSprite;
    public bool rotateProjectileSprite = true;

    [Header("Blast pattern (queue of bullets sweeping downward)")]
    public int blastCount = 9;
    [Tooltip("Seconds between two bullets of the queue")]
    public float blastInterval = 0.1f;
    [Tooltip("The queue starts this many degrees above the aim line and ends this many degrees below it")]
    public float blastSweepAngle = 45f;
    public float blastSpeed = 1.3f;

    [Header("Contact with the player")]
    public int contactDamage = 1;
    public int stompDamage = 2;
    public int dashDamage = 2;
    public float stompBounce = 9f;

    [Header("Look")]
    public SpriteRenderer spriteRenderer;
    public Color hitFlashColor = Color.white;

    public event Action<BossHand> Died;

    public bool IsDead { get { return dead; } }
    public float Health01 { get { return Mathf.Clamp01((float)health / Mathf.Max(1, maxHealth)); } }

    private Rigidbody2D rb;
    private Collider2D body;
    private int health;
    private bool active, dead, warning, enraged;
    private float invincibleUntil, flashUntil;
    private float rise;               // current extra height
    private float targetRise;
    private float riseVelocity;
    private bool chasing;
    private Vector2 home;             // the low position
    private float chaseX;
    private int patternIndex;
    private Color baseColor = Color.white;
    private float bobSeed;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.useFullKinematicContacts = true;
        body = GetComponent<Collider2D>();
        health = maxHealth;
        home = transform.position;
        chaseX = home.x;
        bobSeed = UnityEngine.Random.value * 10f;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (spriteRenderer != null) baseColor = spriteRenderer.color;
    }

    // Called by BossController when the fight starts. startDelay lets the two hands attack in turns.
    public void Activate(float startDelay)
    {
        if (active || dead) return;
        active = true;
        StartCoroutine(AttackLoop(startDelay));
    }

    // Called when the other hand died: faster and meaner
    public void Enrage()
    {
        enraged = true;
        cooldownTime *= 0.6f;
        projectileSpeed *= 1.25f;
    }

    // ---------------------------------------------------------------- attack loop
    private IEnumerator AttackLoop(float startDelay)
    {
        yield return new WaitForSeconds(startDelay);

        while (!dead && !GameOver())
        {
            // 1) fly up
            chasing = false;
            targetRise = attackRise;
            yield return new WaitForSeconds(0.8f);

            // 2) warning
            warning = true;
            AudioManager.Instance.PlayBossWarning();
            yield return new WaitForSeconds(warnTime);
            warning = false;

            // 3) shoot
            Pattern pattern = patterns.Length > 0 ? patterns[patternIndex % patterns.Length] : Pattern.Spread;
            patternIndex++;
            for (int i = 0; i < waves && !dead && !GameOver(); i++)
            {
                if (pattern == Pattern.Blast) yield return FireBlast();
                else Fire(pattern);
                yield return new WaitForSeconds(waveInterval);
            }

            // 4) cooldown: come down, slide toward the player. Time to hit the hand!
            targetRise = 0f;
            chasing = true;
            yield return new WaitForSeconds(cooldownTime);
        }
    }

    private static bool GameOver()
    {
        var gm = Gamemanager.instance;
        return gm != null && gm.isEndGame;
    }

    private Vector2 Muzzle() { return (Vector2)transform.position + muzzleOffset; }

    // angle (degrees) from the hand toward the player
    private float AimAngle(Vector2 from)
    {
        Vector2 aim = Vector2.down;
        var gm = Gamemanager.instance;
        if (gm != null && gm.player != null) aim = (Vector2)gm.player.transform.position - from;
        if (aim.sqrMagnitude < 0.01f) aim = Vector2.down;
        return Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;
    }

    private void Fire(Pattern pattern)
    {
        Vector2 muzzle = Muzzle();
        float baseAngle = AimAngle(muzzle);
        AudioManager.Instance.PlayBossShoot();

        if (pattern == Pattern.Spread)
        {
            // fan of bullets, every second one sways the other way (up/down)
            const int count = 5;
            for (int i = 0; i < count; i++)
            {
                float angle = baseAngle + Mathf.Lerp(-40f, 40f, i / (float)(count - 1));
                Shoot(muzzle, angle, 1f, 3f, (i % 2 == 0) ? 1f : -1f);
            }
        }
        else // Aimed: three fast bullets
        {
            for (int i = -1; i <= 1; i++) Shoot(muzzle, baseAngle + i * 6f, 1.5f, 0f, 1f);
        }
    }

    // BLAST: bullets leave one after another (a queue). The aim line is locked when the blast starts,
    // and every bullet is shot a bit lower than the one before -> a fast sweep from top to bottom.
    // There are gaps in time, so the player can dodge between the bullets.
    private IEnumerator FireBlast()
    {
        float baseAngle = AimAngle(Muzzle());
        float direction = Mathf.Cos(baseAngle * Mathf.Deg2Rad) >= 0f ? 1f : -1f;   // +angle = up when aiming right, -angle = up when aiming left
        float startAngle = baseAngle + direction * blastSweepAngle;
        float endAngle = baseAngle - direction * blastSweepAngle;
        int count = Mathf.Max(2, blastCount);

        for (int i = 0; i < count && !dead && !GameOver(); i++)
        {
            float angle = Mathf.Lerp(startAngle, endAngle, i / (float)(count - 1));
            Shoot(Muzzle(), angle, blastSpeed, 0f, 1f);
            AudioManager.Instance.PlayBossShoot();
            yield return new WaitForSeconds(blastInterval);
        }
    }

    private void Shoot(Vector2 pos, float angleDeg, float speedMul, float sway, float swaySign, float swayAmount = 1.2f)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        BossProjectile.Spawn(pos, new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)), projectileSpeed * speedMul,
            projectileDamage, swayAmount, sway, swaySign, 6f, projectileSize,
            (projectileSprite != null && !tintSprite) ? Color.white : projectileColor, projectileSprite, rotateProjectileSprite);
    }

    // ---------------------------------------------------------------- movement
    private void FixedUpdate()
    {
        if (dead) return;

        rise = Mathf.SmoothDamp(rise, targetRise, ref riseVelocity, moveSmooth);

        if (chasing)
        {
            var gm = Gamemanager.instance;
            if (gm != null && gm.player != null)
            {
                float goal = Mathf.Clamp(gm.player.transform.position.x, home.x - chaseRange, home.x + chaseRange);
                chaseX = Mathf.MoveTowards(chaseX, goal, chaseSpeed * Time.fixedDeltaTime);
            }
        }

        Vector2 pos = new Vector2(chaseX, home.y + rise + Mathf.Sin(Time.time * 2f + bobSeed) * bobAmount);
        if (warning) pos += UnityEngine.Random.insideUnitCircle * 0.08f;   // shaking = "attack is coming"
        rb.MovePosition(pos);
    }

    private void Update()
    {
        if (spriteRenderer == null || dead) return;
        Color c = baseColor;
        if (warning) c = Color.Lerp(baseColor, Color.red, 0.5f + 0.5f * Mathf.Sin(Time.time * 30f));
        else if (enraged) c = Color.Lerp(baseColor, new Color(1f, 0.5f, 0.5f), 0.5f);
        if (Time.time < flashUntil) c = hitFlashColor;
        if (Time.time < invincibleUntil && Time.time >= flashUntil) c.a = 0.75f;
        spriteRenderer.color = c;
    }

    // ---------------------------------------------------------------- damage
    public bool TakeDamage(int amount)
    {
        if (!active || dead || Time.time < invincibleUntil) return false;

        health -= amount;
        invincibleUntil = Time.time + hitInvincibleTime;
        flashUntil = Time.time + 0.12f;
        SpawnBlood();
        CameraShake.Shake(0.15f, 0.12f);

        if (health > 0)
        {
            AudioManager.Instance.PlayBossHit();
            return false;
        }
        AudioManager.Instance.PlayExplosion();
        AudioManager.Instance.PlaySplat();

        dead = true;
        warning = false;
        StopAllCoroutines();
        SpawnBlood();
        SpawnBlood();
        CameraShake.Shake(0.4f, 0.3f);
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        body.enabled = false;
        if (Died != null) Died(this);
        Destroy(gameObject, 0.1f);
        return true;
    }

    private void SpawnBlood()
    {
        var gm = Gamemanager.instance;
        if (gm == null || gm.VFX == null || gm.VFX.Length == 0 || gm.VFX[0] == null) return;
        gm.ApplyVFX(0, gameObject);
    }

    // ---------------------------------------------------------------- touching the player
    private void OnCollisionEnter2D(Collision2D c) { Touch(c); }
    private void OnCollisionStay2D(Collision2D c) { Touch(c); }

    private void Touch(Collision2D c)
    {
        if (dead || !active) return;
        Player player = c.collider.GetComponentInParent<Player>();
        if (player == null) return;

        // dashing into the hand = player hits the hand (never hurts the player)
        if (player.IsDashing)
        {
            TakeDamage(dashDamage);
            return;
        }

        // player lands on top of the hand (or slams into it) = player hits the hand
        bool fromAbove = c.collider.bounds.min.y >= body.bounds.max.y - 0.25f;
        if (fromAbove || player.IsSlamming)
        {
            TakeDamage(stompDamage);
            if (fromAbove && c.rigidbody != null)
                player.Bounce(new Vector2(c.rigidbody.linearVelocity.x * 0.5f, stompBounce), 0.15f);
            return;
        }

        if (player.IsInvincible || Time.time < invincibleUntil) return;   // just got hit = no counter damage
        var gm = Gamemanager.instance;
        if (gm == null) return;
        bool isDeath = gm.TakeDamage(contactDamage);
        if (isDeath) Destroy(c.gameObject);
        else player.Hurt(transform.position);
    }
}
