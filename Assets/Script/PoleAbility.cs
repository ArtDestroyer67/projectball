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
    public GameObject markerPrefab;
    public LayerMask blockMask = ~0;
    public Color reachableColor = new Color(0.3f, 1f, 0.3f, 0.8f);
    public Color blockedColor = new Color(1f, 0.2f, 0.2f, 0.8f);
    public Color cooldownColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
    public TrailRenderer trail;

    public float hoverRadius = 0.8f;
    public float arriveRadius = 0.6f;

    public float dashSpeed = 22f;
    public int dashDamage = 1;

    public float launchSpeed = 12f;
    public float minFlightTime = 0.3f;
    public float maxFlightTime = 1.2f;

    public GrapplePole HoveredPole { get; private set; }
    public bool IsDashing { get { return isDashing; } }
    public bool IsBusy { get { return isDashing || isFlying; } }

    private Rigidbody2D rb;
    private readonly Dictionary<GrapplePole, GameObject> markers = new Dictionary<GrapplePole, GameObject>();
    private GrapplePole target;
    private bool canUsePole = true;
    private bool isDashing;
    private bool isFlying;
    private float timeLimit;
    private Vector2 dashDirection;
    private float currentDashSpeed;
    private float savedGravity;
    private float savedDrag;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void OnDisable()
    {
        CancelAbility();
        foreach (GameObject marker in markers.Values)
        {
            if (marker != null) marker.SetActive(false);
        }
    }

    void OnDestroy()
    {
        foreach (GameObject marker in markers.Values)
        {
            if (marker != null) Destroy(marker);
        }
        markers.Clear();
    }

    void Update()
    {
        Gamemanager gm = Gamemanager.instance;
        bool inputAllowed = !(gm != null && (gm.isPaused || gm.isEndGame));
        HoveredPole = inputAllowed ? FindHoveredPole() : null;

        ShowCrosshair();
        ShowRangeMarkers(inputAllowed && HoveredPole == null && !IsBusy);
    }

    void ShowRangeMarkers(bool allowed)
    {
        List<GrapplePole> dead = null;
        foreach (GrapplePole key in markers.Keys)
        {
            if (key == null)
            {
                if (dead == null) dead = new List<GrapplePole>();
                dead.Add(key);
            }
        }
        if (dead != null)
        {
            foreach (GrapplePole key in dead)
            {
                if (markers[key] != null) Destroy(markers[key]);
                markers.Remove(key);
            }
        }

        GameObject template = markerPrefab != null ? markerPrefab : crosshair;
        if (template == null) return;

        foreach (GrapplePole pole in GrapplePole.All)
        {
            bool inRange = allowed && Vector2.Distance(transform.position, pole.transform.position) <= pole.grappleRadius;

            GameObject marker;
            markers.TryGetValue(pole, out marker);

            if (!inRange)
            {
                if (marker != null) marker.SetActive(false);
                continue;
            }

            if (marker == null)
            {
                marker = Instantiate(template);
                markers[pole] = marker;
            }

            Vector3 position = pole.transform.position;
            position.z = template.transform.position.z;
            marker.transform.position = position;
            marker.SetActive(true);

            Color color = pole.cooldown > 0 ? cooldownColor : (HasLineOfSight(pole) ? reachableColor : blockedColor);
            foreach (SpriteRenderer sprite in marker.GetComponentsInChildren<SpriteRenderer>())
            {
                sprite.color = color;
            }
        }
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

        crosshair.SetActive(HoveredPole != null && HoveredPole.cooldown == 0);

        if (HoveredPole != null)
        {
            Vector3 position = HoveredPole.transform.position;
            position.z = crosshair.transform.position.z;
            crosshair.transform.position = position;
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
            if (distanceToMouse <= closestDistance && HasLineOfSight(pole))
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
        isDashing = true;
    }

    void EndDash(bool reachedPole, bool damageTarget = true)
    {
        if (reachedPole && damageTarget && target != null)
        {
            EnemyWander enemy = target.GetComponentInParent<EnemyWander>();
            if (enemy != null) enemy.TakeDamage(dashDamage);
        }

        rb.gravityScale = savedGravity;
        rb.linearVelocity = Vector2.zero;
        isDashing = false;
        FinishAbility(reachedPole);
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
        bool reachedPole = distance <= arriveRadius;
        bool timeIsUp = Time.time > timeLimit;

        if (isDashing)
        {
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
            EnemyWander enemy = collision.collider.GetComponentInParent<EnemyWander>();
            if (enemy != null)
            {
                enemy.TakeDamage(dashDamage);
                EndDash(true, false);
            }
            else
            {
                EndDash(false);
            }
        }
        else if (isFlying) EndImpulse(false);
    }
}