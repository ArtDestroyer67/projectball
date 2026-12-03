using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Added to the Player automatically by Player.cs.
/// While in the air: hover a pole with the mouse and press Jump (Space) again.
///   Red pole   -> DASH: gravity off, flies in a straight line to the pole.
///   Green pole -> IMPULSE: one impulse, gravity stays on, and the force is solved from the
///                 distance so the arc goes exactly THROUGH the pole.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PoleAbility : MonoBehaviour
{
    enum State { None, Dashing, Flying }

    [Header("Targeting")]
    [Tooltip("How close (world units) the mouse must be to a pole to hover it")]
    public float hoverRadius = 0.8f;
    [Tooltip("Poles further than this from the ball cannot be used")]
    public float maxRange = 14f;

    [Header("Red pole - Dash")]
    public float dashSpeed = 22f;
    [Tooltip("Fraction of dash speed kept when arriving (0 = stop dead)")]
    [Range(0f, 1f)] public float dashExitSpeed = 0.35f;

    [Header("Green pole - Impulse (force from distance)")]
    [Tooltip("Flight time = distance / this. Higher = flatter, faster shot")]
    public float launchSpeed = 12f;
    public float minFlightTime = 0.3f;
    public float maxFlightTime = 1.2f;

    [Header("Common")]
    public float arriveRadius = 0.45f;
    [Tooltip("Pole uses per air-time (refilled on the ground)")]
    public int usesPerAir = 1;
    [Tooltip("Reaching a pole refills the use, so poles can be chained")]
    public bool refreshOnReach = true;
    public float cooldown = 0.1f;
    public bool cameraShake = true;

    public GrapplePole Hovered { get; private set; }
    public bool IsBusy => state != State.None;

    Rigidbody2D rb;
    State state = State.None;
    GrapplePole target;
    int usesLeft;
    float nextUseTime;
    Vector2 lastPos;
    Vector2 dashDir;
    float endTime;
    float savedGravity, savedDrag;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        usesLeft = usesPerAir;
    }

    void OnDisable()
    {
        CancelAbility();
        SetHovered(null);
    }

    // ---------------------------------------------------------------- hover
    void Update()
    {
        var gm = Gamemanager.instance;
        if (gm != null && (gm.isPaused || gm.isEndGame)) { SetHovered(null); return; }
        SetHovered(FindHovered());
    }

    GrapplePole FindHovered()
    {
        if (!GetMouseWorld(out Vector2 mouse)) return null;

        GrapplePole best = null;
        float bestDist = hoverRadius;
        Vector2 me = transform.position;
        foreach (var p in GrapplePole.All)
        {
            if (p == null) continue;
            Vector2 pp = p.transform.position;
            if (Vector2.Distance(me, pp) > maxRange) continue;
            float d = Vector2.Distance(mouse, pp);
            if (d <= bestDist) { bestDist = d; best = p; }
        }
        return best;
    }

    void SetHovered(GrapplePole p)
    {
        if (p == Hovered) return;
        if (Hovered != null) Hovered.SetHovered(false);
        Hovered = p;
        if (Hovered != null) Hovered.SetHovered(true);
    }

    bool GetMouseWorld(out Vector2 world)
    {
        world = default;
        var cam = Camera.main;
        if (cam == null) return false;

        Vector3 sp = Vector3.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
        sp = Input.mousePosition;
#elif ENABLE_INPUT_SYSTEM
        if (Mouse.current == null) return false;
        sp = Mouse.current.position.ReadValue();
#else
        return false;
#endif
        sp.z = Mathf.Abs(cam.transform.position.z);
        world = cam.ScreenToWorldPoint(sp);
        return true;
    }

    // ---------------------------------------------------------------- use
    /// <summary>Called by Player when Jump is pressed in the air. Returns true if a pole fired.</summary>
    public bool TryUse()
    {
        if (state != State.None) return false;
        if (Hovered == null) return false;
        if (usesLeft <= 0 || Time.time < nextUseTime) return false;

        target = Hovered;
        usesLeft--;
        lastPos = rb.position;

        if (target.type == PoleType.Red_Dash) StartDash();
        else StartImpulse();

        if (cameraShake) CameraShake.Shake(0.1f, 0.08f);
        return true;
    }

    /// <summary>Called by Player every physics step it is standing on something.</summary>
    public void NotifyGrounded()
    {
        if (state == State.None) usesLeft = usesPerAir;
    }

    public void CancelAbility()
    {
        if (rb == null) return;
        if (state == State.Dashing) rb.gravityScale = savedGravity;
        if (state == State.Flying) rb.linearDamping = savedDrag;
        state = State.None;
        target = null;
    }

    // ---- red: dash ----
    void StartDash()
    {
        Vector2 to = (Vector2)target.transform.position - rb.position;
        dashDir = to.normalized;
        savedGravity = rb.gravityScale;
        rb.gravityScale = 0f;
        rb.linearVelocity = dashDir * dashSpeed;
        endTime = Time.time + to.magnitude / dashSpeed + 0.25f;
        state = State.Dashing;
    }

    void EndDash(bool reached)
    {
        rb.gravityScale = savedGravity;
        rb.linearVelocity = dashDir * dashSpeed * dashExitSpeed;
        state = State.None;
        Finish(reached);
    }

    // ---- green: impulse with gravity ----
    void StartImpulse()
    {
        Vector2 d = (Vector2)target.transform.position - rb.position;
        Vector2 g = Physics2D.gravity * rb.gravityScale;

        // Flight time grows with distance -> farther pole = bigger impulse automatically.
        float T = Mathf.Clamp(d.magnitude / Mathf.Max(0.01f, launchSpeed), minFlightTime, maxFlightTime);

        // Solve  d = v*T + 1/2*g*T^2  for v. (+dt term because Box2D integrates in discrete steps.)
        Vector2 v = d / T - 0.5f * g * (T + Time.fixedDeltaTime);

        savedDrag = rb.linearDamping;
        rb.linearDamping = 0f;                 // drag would make the arc miss the pole
        rb.linearVelocity = Vector2.zero;      // same shot no matter how fast we were moving
        rb.AddForce(v * rb.mass, ForceMode2D.Impulse);

        endTime = Time.time + T + 0.15f;
        state = State.Flying;
    }

    void EndImpulse(bool reached)
    {
        rb.linearDamping = savedDrag;
        state = State.None;
        Finish(reached);
    }

    void Finish(bool reached)
    {
        nextUseTime = Time.time + cooldown;
        if (reached && refreshOnReach) usesLeft = usesPerAir;
        target = null;
    }

    // ---------------------------------------------------------------- physics
    void FixedUpdate()
    {
        Vector2 pos = rb.position;

        if (state != State.None)
        {
            if (target == null) { CancelAbility(); lastPos = pos; return; }

            Vector2 tp = target.transform.position;
            bool reached = DistToSegment(tp, lastPos, pos) <= arriveRadius;

            if (state == State.Dashing)
            {
                Vector2 to = tp - pos;
                if (reached || Vector2.Dot(to, dashDir) <= 0f) EndDash(true);
                else if (Time.time > endTime) EndDash(false);
                else rb.linearVelocity = dashDir * dashSpeed;   // straight line, no gravity
            }
            else // Flying
            {
                if (reached) EndImpulse(true);
                else if (Time.time > endTime) EndImpulse(false);
            }
        }

        lastPos = pos;
    }

    // hit a wall / floor mid-ability -> stop it
    void OnCollisionEnter2D(Collision2D collision)
    {
        if (state == State.Dashing) EndDash(false);
        else if (state == State.Flying) EndImpulse(false);
    }

    static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float l = ab.sqrMagnitude;
        if (l < 1e-6f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l);
        return Vector2.Distance(p, a + ab * t);
    }
}
