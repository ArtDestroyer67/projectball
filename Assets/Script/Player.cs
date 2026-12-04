using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Player : MonoBehaviour
{
    private Rigidbody2D rb2d;
    private PoleAbility pole;

    [Header("Ground movement (ball feel, no spinning body)")]
    [Tooltip("Top speed on the ground (units per second)")]
    public float MoveSpeed = 7f;
    [Tooltip("How quickly the ball speeds up. Lower = heavier / more momentum")]
    public float Acceleration = 25f;
    [Tooltip("Extra acceleration multiplier when pressing the opposite direction")]
    public float TurnBoost = 2f;
    [Tooltip("ON = the ball stops instantly when no key is pressed on the ground. OFF = uses the smooth braking below")]
    public bool InstantStop = true;
    [Tooltip("Smooth braking when no key is pressed (only used when Instant Stop is OFF). Lower = slides longer and eases out slowly, higher = stops sooner (still smooth)")]
    public float StopSmoothing = 4f;
    [Tooltip("Small constant braking so the last bit of the slide does not crawl forever")]
    public float MinStopDeceleration = 1.5f;
    [Tooltip("Slowdown in the air when no key is pressed (0 = keep all momentum)")]
    public float AirDrag = 0.8f;

    [Header("Visual roll (sprite in a child object)")]
    [Tooltip("Rotate the sprite in the direction the player moves (the physics body never rotates)")]
    public bool RollVisual = true;
    [Tooltip("1 = looks like a real rolling ball. Lower = slower spin")]
    public float RollMultiplier = 1f;
    [Tooltip("Spin speed limit in degrees per second")]
    public float MaxSpinSpeed = 900f;

    [Header("Jump")]
    public float JumpForce = 3;
    [Tooltip("Grace time after leaving the ground in which a jump is still allowed")]
    public float CoyoteTime = 0.1f;
    [Tooltip("Minimum time between two jumps")]
    public float JumpCooldown = 0.2f;

    [Header("Air control")]
    [Tooltip("How fast the ball changes sideways speed in the air")]
    public float AirAcceleration = 15f;
    [Tooltip("Maximum sideways speed in the air")]
    public float MaxAirSpeed = 5f;

    private float moveInput;
    private bool jumpAble;
    private bool touchingGround;
    private float lastGroundedTime = -10f;
    private float lastJumpTime = -10f;
    private bool touchingWall;
    private float wallNormalX;

    [Header("Hurt")]
    public float InvincibleTime = 2f;
    [Range(0f, 1f)] public float HurtAlpha = 0.5f;
    public float BounceForce = 4f;
    public float BounceUp = 3f;
    [Tooltip("Time after being hit in which the ball flies freely (no steering) so the bounce is visible")]
    public float HurtControlLock = 0.35f;
    [Tooltip("Bounciness of the ball while it is bouncing off after a hit")]
    [Range(0f, 1f)] public float HurtBounciness = 0.5f;
    public SpriteRenderer spriteRenderer;
    private float invincibleUntil = -10f;
    private float controlLockUntil = -10f;

    private Transform visual;
    private float ballRadius = 0.5f;
    private PhysicsMaterial2D walkMaterial;
    private PhysicsMaterial2D bounceMaterial;
    private bool bouncing;

    private bool HurtActive { get { return Time.time < invincibleUntil; } }
    public bool IsInvincible { get { return HurtActive || (pole != null && pole.IsDashing); } }

    void Start()
    {
        rb2d = GetComponent<Rigidbody2D>();
        // The physics body never rotates -> predictable movement.
        // Only the sprite (in a child object) rolls, see UpdateVisualRoll().
        rb2d.freezeRotation = true;
        rb2d.angularVelocity = 0f;
        transform.rotation = Quaternion.identity;

        var circle = GetComponent<CircleCollider2D>();
        if (circle != null)
            ballRadius = Mathf.Max(0.05f, circle.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y)));

        // No friction (steering is done by code, so no sticking to walls), bouncy only after a hit
        walkMaterial = new PhysicsMaterial2D("PlayerRoll") { friction = 0f, bounciness = 0f };
        bounceMaterial = new PhysicsMaterial2D("PlayerBounce") { friction = 0f, bounciness = HurtBounciness };
        SetMaterial(walkMaterial);

        SetupVisual();

        pole = GetComponent<PoleAbility>();
        if (pole == null) pole = gameObject.AddComponent<PoleAbility>();
    }

    void Update()
    {
        UpdateVisualRoll();
        UpdateBounceMaterial();

        if (spriteRenderer != null && invincibleUntil > 0f && !HurtActive)
        {
            SetAlpha(1f);
            invincibleUntil = -10f;
        }

        var gm = Gamemanager.instance;
        if (gm != null && (gm.isPaused || gm.isEndGame))
        {
            moveInput = 0f;
            jumpAble = false;
            return;
        }

        // Read input here, apply physics in FixedUpdate
        moveInput = GetHorizontal();
        if (JumpPressed()) jumpAble = true;
    }

    void FixedUpdate()
    {
        bool grounded = touchingGround;
        touchingGround = false;
        bool wall = touchingWall;
        touchingWall = false;
        if (grounded)
        {
            lastGroundedTime = Time.time;
            pole.NotifyGrounded();
        }

        if (!pole.IsBusy) Walk(grounded, wall);
        Jump(grounded);
    }

    private void Walk(bool grounded, bool wall)
    {
        // Just got hit: let the bounce fly, don't steer yet
        if (Time.time < controlLockUntil) { rb2d.angularVelocity = 0f; return; }

        float input = moveInput;
        // Don't push into a wall while airborne (prevents wall climbing / sticking)
        if (wall && !grounded && input * wallNormalX < 0f) input = 0f;

        Vector2 v = rb2d.linearVelocity;
        bool hasInput = Mathf.Abs(input) > 0.01f;

        // still counts as "on the ground" for a split second, so tiny bumps do not cancel the braking
        bool onGround = grounded
            || (Time.time - lastGroundedTime < 0.08f && Time.time - lastJumpTime > 0.15f);

        if (onGround)
        {
            if (hasInput)
            {
                bool reversing = v.x * input < 0f;
                bool tooFast = Mathf.Abs(v.x) >= MoveSpeed && !reversing;   // keep momentum from dashes / bounces
                if (!tooFast)
                {
                    float rate = Acceleration * (reversing ? TurnBoost : 1f);
                    v.x = Mathf.MoveTowards(v.x, input * MoveSpeed, rate * Time.fixedDeltaTime);
                }
            }
            else if (InstantStop)
            {
                v.x = 0f;   // key released -> stop right away
            }
            else
            {
                // ease-out stop: fast at first, then gently slows down to a full stop
                v.x *= Mathf.Exp(-StopSmoothing * Time.fixedDeltaTime);
                v.x = Mathf.MoveTowards(v.x, 0f, MinStopDeceleration * Time.fixedDeltaTime);
                if (Mathf.Abs(v.x) < 0.05f) v.x = 0f;
            }
        }
        else if (hasInput)
        {
            bool belowMax = Mathf.Abs(v.x) < MaxAirSpeed;
            bool turningAround = v.x * input < 0f;
            if (belowMax || turningAround)
                v.x = Mathf.MoveTowards(v.x, input * MaxAirSpeed, AirAcceleration * Time.fixedDeltaTime);
        }
        else
        {
            v.x *= Mathf.Exp(-AirDrag * Time.fixedDeltaTime);
        }

        rb2d.linearVelocity = v;
        rb2d.angularVelocity = 0f;
    }

    private void Jump(bool grounded)
    {
        if (!jumpAble) return;
        jumpAble = false;

        bool canJump = Time.time - lastGroundedTime <= CoyoteTime
                       && Time.time - lastJumpTime > JumpCooldown;
        if (!canJump)
        {
            if (!grounded) pole.TryUse();
            return;
        }

        Vector2 v = rb2d.linearVelocity;
        v.y = 0f;
        rb2d.linearVelocity = v;

        rb2d.AddForce(Vector2.up * JumpForce, ForceMode2D.Impulse);
        lastJumpTime = Time.time;
        lastGroundedTime = -10f;
    }

    private void OnCollisionEnter2D(Collision2D collision) { CheckGround(collision); }
    private void OnCollisionStay2D(Collision2D collision)  { CheckGround(collision); }

    private void CheckGround(Collision2D collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector2 normal = collision.GetContact(i).normal;
            if (normal.y > 0.5f)
            {
                touchingGround = true;
            }
            else if (Mathf.Abs(normal.y) < 0.3f && Mathf.Abs(normal.x) > 0.5f)
            {
                touchingWall = true;
                wallNormalX = normal.x;
            }
        }
    }

    public void Hurt(Vector2 sourcePosition)
    {
        invincibleUntil = Time.time + InvincibleTime;
        SetAlpha(HurtAlpha);

        Vector2 direction = (Vector2)transform.position - sourcePosition;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.up;

        Vector2 bounce = direction.normalized * BounceForce;
        bounce.y = Mathf.Max(bounce.y, BounceUp);
        rb2d.linearVelocity = bounce;
        controlLockUntil = Time.time + HurtControlLock;
        bounceMaterial.bounciness = HurtBounciness;
        SetMaterial(bounceMaterial);
        bouncing = true;
    }

    private void UpdateBounceMaterial()
    {
        if (bouncing && Time.time >= controlLockUntil)
        {
            bouncing = false;
            SetMaterial(walkMaterial);
        }
    }

    private void SetMaterial(PhysicsMaterial2D m)
    {
        rb2d.sharedMaterial = m;
        foreach (var col in GetComponents<Collider2D>()) col.sharedMaterial = m;
    }

    // ---------- Visual: sprite lives in a child and rolls with the movement ----------
    private void SetupVisual()
    {
        // 1) You already made a child with a SpriteRenderer and assigned it -> use it
        if (spriteRenderer != null && spriteRenderer.gameObject != gameObject)
        {
            visual = spriteRenderer.transform;
            return;
        }

        // 2) Sprite is on the player root (the default prefab) -> move it into a child
        var rootSr = GetComponent<SpriteRenderer>();
        if (rootSr == null)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            return;
        }

        var child = new GameObject("Visual");
        child.layer = gameObject.layer;
        child.transform.SetParent(transform, false);
        child.transform.SetAsFirstSibling();

        var sr = child.AddComponent<SpriteRenderer>();
        sr.sprite = rootSr.sprite;
        sr.color = rootSr.color;
        sr.sharedMaterial = rootSr.sharedMaterial;
        sr.flipX = rootSr.flipX;
        sr.flipY = rootSr.flipY;
        sr.sortingLayerID = rootSr.sortingLayerID;
        sr.sortingOrder = rootSr.sortingOrder;
        sr.drawMode = rootSr.drawMode;
        if (rootSr.drawMode != SpriteDrawMode.Simple) sr.size = rootSr.size;
        sr.maskInteraction = rootSr.maskInteraction;

        rootSr.enabled = false;   // the root no longer draws, the child does
        spriteRenderer = sr;
        visual = child.transform;
    }

    private void UpdateVisualRoll()
    {
        if (!RollVisual || visual == null || rb2d == null) return;

        // rolling right = clockwise. angle per second = speed / radius
        float vx = rb2d.linearVelocity.x;
        if (Mathf.Abs(vx) < 0.05f) return;   // no tiny creeping rotation
        float spin = -vx / ballRadius * Mathf.Rad2Deg * RollMultiplier;
        spin = Mathf.Clamp(spin, -MaxSpinSpeed, MaxSpinSpeed);
        visual.Rotate(0f, 0f, spin * Time.deltaTime);
    }

    private void SetAlpha(float alpha)
    {
        if (spriteRenderer == null) return;
        Color c = spriteRenderer.color;
        c.a = alpha;
        spriteRenderer.color = c;
    }

    public void ResetRigibody()
    {
        if (pole != null) pole.CancelAbility();
        rb2d.Sleep();
    }
    private float GetHorizontal()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetAxis("Horizontal");
#elif ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return 0f;
        float h = 0f;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) h -= 1f;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) h += 1f;
        return h;
#else
        return 0f;
#endif
    }

    private bool JumpPressed()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetButtonDown("Jump");
#elif ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return false;
#endif
    }
}
