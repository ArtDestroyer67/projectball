using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D))]
public class PoleAbility : MonoBehaviour
{
    public GameObject crosshair;
    public GameObject dashface;
    public LayerMask blockMask = ~0;
    [Range(0f, 1f)] public float idleAlpha = 0.5f;
    public Color blockedColor = new Color(1f, 0.2f, 0.2f, 0.8f);
    public TrailRenderer trail;

    public float hoverRadius = 0.8f;
    public float arriveRadius = 0.6f;

    public float dashSpeed = 22f;
    public int dashDamage = 1;
    [Tooltip("Bounce away speed when the dash hits an enemy")]
    public float enemyHitBounceSpeed = 8f;
    public float enemyHitBounceUp = 4f;
    [Tooltip("Time the player flies freely after the bounce (no steering)")]
    public float enemyHitBounceLock = 0.35f;

    public float launchSpeed = 12f;
    public float minFlightTime = 0.3f;
    public float maxFlightTime = 1.2f;

    public GrapplePole HoveredPole { get; private set; }
    public bool IsDashing { get { return isDashing; } }
    public bool IsBusy { get { return isDashing || isFlying; } }

    private Rigidbody2D rb;
    private Player player;
    private GrapplePole lockedPole;
    private bool mouseOnPole;
    private SpriteRenderer[] crosshairSprites;
    private Color[] crosshairColors;
    private GrapplePole target;
    private bool canUsePole = true;
    private bool isDashing;
    private bool isFlying;
    private float timeLimit;
    private Vector2 dashDirection;
    private float currentDashSpeed;
    private float savedGravity;
    private float savedDrag;
    private readonly HashSet<IDamageable> hitEnemies = new HashSet<IDamageable>();

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        player = GetComponent<Player>();
        if (crosshair != null)
        {
            crosshairSprites = crosshair.GetComponentsInChildren<SpriteRenderer>(true);
            crosshairColors = new Color[crosshairSprites.Length];
            for (int i = 0; i < crosshairSprites.Length; i++)
            {
                crosshairColors[i] = crosshairSprites[i].color;
            }
        }
    }

    void OnDisable()
    {
        CancelAbility();
    }

    void Update()
    {
        Gamemanager gm = Gamemanager.instance;
        bool inputAllowed = !(gm != null && (gm.isPaused || gm.isEndGame));

        if (!inputAllowed)
        {
            lockedPole = null;
            mouseOnPole = false;
        }
        else if (!IsBusy)
        {
            GrapplePole hovered = FindHoveredPole();
            mouseOnPole = hovered != null;
            if (hovered != null) lockedPole = hovered;
            else if (!IsLockValid(lockedPole)) lockedPole = FindNearestPole();
        }

        HoveredPole = lockedPole;
        ShowCrosshair();
    }

    bool IsLockValid(GrapplePole pole)
    {
        if (pole == null) return false;
        if (pole.cooldown > 0) return false;
        if (Vector2.Distance(transform.position, pole.transform.position) > pole.grappleRadius) return false;
        return HasLineOfSight(pole);
    }

    GrapplePole FindNearestPole()
    {
        GrapplePole nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (GrapplePole pole in GrapplePole.All)
        {
            if (pole.cooldown > 0) continue;

            float distance = Vector2.Distance(transform.position, pole.transform.position);
            if (distance > pole.grappleRadius || distance >= nearestDistance) continue;
            if (!HasLineOfSight(pole)) continue;

            nearestDistance = distance;
            nearest = pole;
        }

        return nearest;
    }

    public bool HasLineOfSight(GrapplePole pole)
    {
        Vector2 start = transform.position;
        Vector2 end = pole.transform.position;

        RaycastHit2D[] hits = Physics2D.LinecastAll(start, end, blockMask);
        foreach (RaycastHit2D hit in hits)
        {
            Collider2D other = hit.collider;
            if (other.isTrigger) continue;
            if (other.attachedRigidbody == rb) continue;
            if (other.GetComponentInParent<GrapplePole>() != null) continue;
            return false;
        }
        return true;
    }

    void ShowCrosshair()
    {
        if (crosshair == null) return;

        bool show = HoveredPole != null && HoveredPole.cooldown == 0;
        crosshair.SetActive(show);
        if (!show) return;

        Vector3 position = HoveredPole.transform.position;
        position.z = crosshair.transform.position.z;
        crosshair.transform.position = position;

        bool blocked = !HasLineOfSight(HoveredPole);
        for (int i = 0; i < crosshairSprites.Length; i++)
        {
            Color color = blocked ? blockedColor : crosshairColors[i];
            if (!mouseOnPole) color.a *= idleAlpha;
            crosshairSprites[i].color = color;
        }
    }

    GrapplePole FindHoveredPole()
    {
        Vector2 mouse;
        if (!GetMouseWorldPosition(out mouse)) return null;

        GrapplePole closest = null;
        float closestDistance = hoverRadius;

        foreach (GrapplePole pole in GrapplePole.All)
        {
            float distanceToPlayer = Vector2.Distance(transform.position, pole.transform.position);
            if (distanceToPlayer > pole.grappleRadius) continue;

            float distanceToMouse = Vector2.Distance(mouse, pole.transform.position);
            if (distanceToMouse <= closestDistance)
            {
                closestDistance = distanceToMouse;
                closest = pole;
            }
        }

        return closest;
    }

    bool GetMouseWorldPosition(out Vector2 worldPosition)
    {
        worldPosition = Vector2.zero;

        Camera cam = Camera.main;
        if (cam == null) return false;

        Vector3 screenPosition = Vector3.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
        screenPosition = Input.mousePosition;
#elif ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return false;
        screenPosition = Mouse.current.position.ReadValue();
#endif
        screenPosition.z = Mathf.Abs(cam.transform.position.z);
        worldPosition = cam.ScreenToWorldPoint(screenPosition);
        return true;
    }

    public bool TryUse()
    {
        if (IsBusy) return false;
        if (HoveredPole == null) return false;
        if (!canUsePole) return false;
        if(HoveredPole.cooldown > 0) return false;
        if (!HasLineOfSight(HoveredPole)) return false;

        target = HoveredPole;
        canUsePole = false;

        if (target.type == PoleType.Red_Dash)
        {
            StartDash();
        }
        else
        {
            StartImpulse();
        }
        trail.time = 0.5f;
        dashface.SetActive(true);
        HoveredPole.cooldown = HoveredPole.defualtPoleCooldown;

        CameraShake.Shake(0.1f, 0.08f);
        AudioManager.Instance.PlayGrapple(target.type == PoleType.Red_Dash);
        return true;
    }

    public void NotifyGrounded()
    {
        if (!IsBusy) canUsePole = true;
    }

    public void CancelAbility()
    {
        if (rb == null) return;

        if (isDashing) rb.gravityScale = savedGravity;
        if (isFlying) rb.linearDamping = savedDrag;

        isDashing = false;
        isFlying = false;
        target = null;
        if (trail != null) trail.time = 0;
        if (dashface != null) dashface.SetActive(false);
    }

    void StartDash()
    {
        Vector2 toPole = (Vector2)target.transform.position - rb.position;
        dashDirection = toPole.normalized;

        savedGravity = rb.gravityScale;
        rb.gravityScale = 0f;
        currentDashSpeed = dashSpeed * Mathf.Max(0.01f, target.speedMultiplier);
        rb.linearVelocity = dashDirection * currentDashSpeed;

        timeLimit = Time.time + toPole.magnitude / currentDashSpeed + 0.25f;
        hitEnemies.Clear();
        isDashing = true;
    }

    bool HitEnemy(IDamageable enemy)
    {
        if (enemy == null || !hitEnemies.Add(enemy)) return false;
        enemy.TakeDamage(dashDamage);
        var self = GetComponent<Player>();
        if (self != null) self.GiveGrace(0.6f);
        return true;
    }

    bool DashHitbox()
    {
        Collider2D body = GetComponent<Collider2D>();
        if (body == null) return false;

        IDamageable targetEnemy = target != null ? target.GetComponentInParent<IDamageable>() : null;
        bool hitTarget = false;

        Collider2D[] overlaps = Physics2D.OverlapCircleAll(body.bounds.center, body.bounds.extents.x);
        foreach (Collider2D other in overlaps)
        {
            IDamageable enemy = other.GetComponentInParent<IDamageable>();
            if (enemy == null) continue;

            HitEnemy(enemy);
            if (enemy == targetEnemy) hitTarget = true;
        }

        if (!hitTarget) return false;
        EndDash(true, true);
        return true;
    }

    void EndDash(bool reachedPole, bool bounceOffEnemy = false)
    {
        rb.gravityScale = savedGravity;
        rb.linearVelocity = Vector2.zero;
        isDashing = false;
        FinishAbility(reachedPole);

        // hit an enemy with the grapple dash -> bounce back off it
        if (bounceOffEnemy && player != null)
        {
            Vector2 bounce = -dashDirection * enemyHitBounceSpeed + Vector2.up * enemyHitBounceUp;
            player.Bounce(bounce, enemyHitBounceLock);
        }
    }

    void StartImpulse()
    {
        Vector2 toPole = (Vector2)target.transform.position - rb.position;
        Vector2 gravity = Physics2D.gravity * rb.gravityScale;

        float speed = launchSpeed * Mathf.Max(0.01f, target.speedMultiplier);
        float flightTime = toPole.magnitude / speed;
        flightTime = Mathf.Clamp(flightTime, minFlightTime, maxFlightTime);

        Vector2 velocity = toPole / flightTime - 0.5f * gravity * (flightTime + Time.fixedDeltaTime);
        velocity *= Mathf.Max(0f, target.reachMultiplier);

        savedDrag = rb.linearDamping;
        rb.linearDamping = 0f;
        rb.linearVelocity = Vector2.zero;
        rb.AddForce(velocity * rb.mass, ForceMode2D.Impulse);

        timeLimit = Time.time + flightTime + 0.15f;
        isFlying = true;
    }

    void EndImpulse(bool reachedPole)
    {
        rb.linearDamping = savedDrag;
        isFlying = false;
        FinishAbility(reachedPole);
    }

    void FinishAbility(bool reachedPole)
    {
        if (reachedPole) canUsePole = true;
        target = null;
        trail.time = 0;
        dashface.SetActive(false);
    }

    void FixedUpdate()
    {
        if (!IsBusy) return;

        if (target == null)
        {
            CancelAbility();
            return;
        }

        float distance = Vector2.Distance(rb.position, target.transform.position);
        bool targetIsEnemy = isDashing && target.GetComponentInParent<IDamageable>() != null;
        bool reachedPole = !targetIsEnemy && distance <= arriveRadius;
        bool timeIsUp = Time.time > timeLimit;

        if (isDashing)
        {
            if (DashHitbox()) return;

            if (reachedPole || timeIsUp)
            {
                EndDash(reachedPole);
            }
            else
            {
                dashDirection = ((Vector2)target.transform.position - rb.position).normalized;
                rb.linearVelocity = dashDirection * currentDashSpeed;
            }
        }
        else if (isFlying)
        {
            if (reachedPole || timeIsUp)
            {
                EndImpulse(reachedPole);
            }
        }
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (isDashing)
        {
            IDamageable enemy = collision.collider.GetComponentInParent<IDamageable>();
            if (enemy != null)
            {
                HitEnemy(enemy);
                EndDash(true, true);
            }
            else
            {
                EndDash(false);
            }
        }
        else if (isFlying) EndImpulse(false);
    }
}