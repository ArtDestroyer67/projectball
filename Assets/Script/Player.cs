using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Player : MonoBehaviour
{
    private Rigidbody2D rb2d;
    private PoleAbility pole;

    [Header("Ground movement (normal walking character)")]
    [Tooltip("Walking speed on the ground. Starts and stops instantly, no sliding")]
    public float MoveSpeed = 7f;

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

    [Header("Air control (physics)")]
    [Tooltip("Sideways push while in the air. The body keeps its momentum, only pushed by force")]
    public float AirForce = 12f;
    [Tooltip("Push multiplier when pressing the OPPOSITE way in the air. Higher = slows down / turns around faster")]
    public float AirBrakeMultiplier = 2.5f;
    [Tooltip("The air push stops once the ball is this fast sideways")]
    public float MaxAirSpeed = 6f;

    private float moveInput;
    private bool jumpAble;
    private bool touchingGround;
    private float lastGroundedTime = -10f;
    private float lastJumpTime = -10f;
    private bool touchingWall;
    private Transform touchingGroundTransform;
    private Transform lastPlatform;
    private Vector2 lastPlatformPos;
    private Vector2 platformVelocity;
    private float wallNormalX;

    [Header("Moving platforms")]
    [Tooltip("ON: the Player becomes a child of a moving platform while standing on it and is un-parented when it jumps / leaves (no inherited speed = no far jump). OFF: old velocity-follow behaviour")]
    public bool ParentToMovingPlatforms = true;
    private Transform ridingPlatform;
    private Transform originalParent;

    [Header("Ground slam (press Ctrl in the air)")]
    [Tooltip("Dive speed (units per second)")]
    public float SlamSpeed = 24f;
    [Tooltip("Enemies inside this radius take damage when the slam lands")]
    public float SlamRadius = 3f;
    public int SlamDamage = 2;
    [Tooltip("Time before another slam is allowed")]
    public float SlamCooldown = 0.3f;
    [Tooltip("Player cannot be hurt while diving")]
    public bool InvincibleWhileSlamming = true;
    [Tooltip("Slam hitbox (size) that sits slightly BELOW the ball. Enemies touched by it take the slam damage before they can touch the player")]
    public Vector2 SlamHitboxSize = new Vector2(1.4f, 0.8f);
    [Tooltip("Slam hitbox centre relative to the player. Negative Y = lower than the ball")]
    public Vector2 SlamHitboxOffset = new Vector2(0f, -0.5f);
    [Tooltip("Player cannot be hurt for this long after a slam lands (enemy under the ball can no longer hurt you right after the slam)")]
    public float SlamLandGrace = 0.6f;
    public float SlamShakeDuration = 0.25f;
    public float SlamShakeMagnitude = 0.2f;
    [Tooltip("Slam shockwave = Gamemanager.VFX[this index]")]
    public int SlamVFXIndex = 2;
    [Tooltip("Only used as a fallback when Gamemanager.VFX[SlamVFXIndex] is empty (generated ring)")]
    public Color SlamRingColor = new Color(1f, 0.6f, 0.2f, 0.9f);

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
    private bool slamming;
    private bool slamQueued;
    private float slamStartTime;
    private float nextSlamTime;
    private readonly HashSet<IDamageable> slamHit = new HashSet<IDamageable>();   // each enemy takes damage once per slam

    // Dialogue / cutscenes set this to true to freeze the player's controls (movement, jump, slam, grapple)
    public static bool InputLocked;

    private float graceUntil = -10f;

    private bool HurtActive { get { return Time.time < invincibleUntil; } }
    public bool IsInvincible { get { return HurtActive || Time.time < graceUntil || (pole != null && pole.IsDashing) || (InvincibleWhileSlamming && slamming); } }
    public bool IsSlamming { get { return slamming; } }
    public bool IsDashing { get { return pole != null && pole.IsDashing; } }

    // Short protection after the player HITS something (so the hit target cannot hurt back in the same moment)
    public void GiveGrace(float seconds) { graceUntil = Mathf.Max(graceUntil, Time.time + seconds); }

    void Start()
    {
        InputLocked = false;
        rb2d = GetComponent<Rigidbody2D>();
        // The physics body never rotates -> predictable movement.
        // Only the sprite (in a child object) rolls, see UpdateVisualRoll().
        rb2d.freezeRotation = true;
        rb2d.angularVelocity = 0f;
        rb2d.collisionDetectionMode = CollisionDetectionMode2D.Continuous;   // fast slam must not tunnel through floors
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
        if ((gm != null && (gm.isPaused || gm.isEndGame)) || InputLocked)
        {
            moveInput = 0f;
            jumpAble = false;
            slamQueued = false;
            return;
        }

        // Read input here, apply physics in FixedUpdate
        moveInput = GetHorizontal();
        if (JumpPressed()) jumpAble = true;
        if (SlamPressed()) slamQueued = true;
    }

    void FixedUpdate()
    {
        bool grounded = touchingGround;
        touchingGround = false;
        bool wall = touchingWall;
        touchingWall = false;
        UpdatePlatformVelocity(grounded);
        if (grounded)
        {
            lastGroundedTime = Time.time;
            pole.NotifyGrounded();
        }

        bool slamRequested = slamQueued;
        slamQueued = false;

        if (slamming)
        {
            if (pole.IsBusy || Time.time - slamStartTime > 3f)
            {
                slamming = false;   // dash took over / safety timeout
            }
            else if (grounded)
            {
                Land();
            }
            else
            {
                jumpAble = false;
                rb2d.linearVelocity = new Vector2(0f, -SlamSpeed);
                rb2d.angularVelocity = 0f;
                SlamHitboxDamage();
                return;
            }
        }
        else if (slamRequested && !grounded && !pole.IsBusy && Time.time >= nextSlamTime)
        {
            StartSlam();
            return;
        }

        if (!pole.IsBusy) Walk(grounded, wall);
        Jump(grounded);
    }

    // ---------- Moving platforms ----------
    // Velocity of the thing we stand on (0 for normal ground). Walking is relative to it,
    // so the player rides moving platforms smoothly with real physics (no teleporting).
    private void UpdatePlatformVelocity(bool grounded)
    {
        Transform ground = touchingGroundTransform;
        touchingGroundTransform = null;

        if (ParentToMovingPlatforms)
        {
            // the transform hierarchy carries us, so no velocity is added in Walk()
            platformVelocity = Vector2.zero;
            lastPlatform = null;
            if (grounded && ground != null && IsMovingPlatform(ground)) AttachToPlatform(ground);
            else DetachFromPlatform();
            return;
        }

        if (grounded && ground != null)
        {
            Vector2 pos = ground.position;
            platformVelocity = (ground == lastPlatform) ? (pos - lastPlatformPos) / Time.fixedDeltaTime : Vector2.zero;
            lastPlatform = ground;
            lastPlatformPos = pos;
        }
        else
        {
            platformVelocity = Vector2.zero;
            lastPlatform = null;
        }
    }

    private static bool IsMovingPlatform(Transform t)
    {
        return t.GetComponentInParent<WaypointMover>() != null
            || t.GetComponentInParent<SensorMover>() != null
            || t.GetComponentInParent<PlatformCarry>() != null;
    }

    private void AttachToPlatform(Transform platform)
    {
        if (ridingPlatform == platform) return;
        if (ridingPlatform == null) originalParent = transform.parent;
        ridingPlatform = platform;
        transform.SetParent(platform, true);
    }

    // Un-parent (called when the player leaves the platform or jumps)
    private void DetachFromPlatform()
    {
        if (ridingPlatform == null) return;
        ridingPlatform = null;
        transform.SetParent(originalParent, true);
    }

    private void OnDisable() { DetachFromPlatform(); }

    // Called by hits / grapple: throws the player away and gives up steering for a moment
    public void Bounce(Vector2 velocity, float lockTime)
    {
        slamming = false;
        rb2d.linearVelocity = velocity;
        controlLockUntil = Time.time + lockTime;
        bounceMaterial.bounciness = HurtBounciness;
        SetMaterial(bounceMaterial);
        bouncing = true;
    }

    // ---------- Ground slam ----------
    private void StartSlam()
    {
        slamming = true;
        slamHit.Clear();
        slamStartTime = Time.time;
        jumpAble = false;
        AudioManager.Instance.PlaySlamStart();
        rb2d.linearVelocity = new Vector2(0f, -SlamSpeed);
    }

    // Slam hitbox: a box placed slightly below the ball. Enemies in it are hit first (once per slam),
    // so they take the damage instead of the player.
    private void SlamHitboxDamage()
    {
        Vector2 center = (Vector2)transform.position + SlamHitboxOffset;
        foreach (var col in Physics2D.OverlapBoxAll(center, SlamHitboxSize, 0f))
        {
            var enemy = col.GetComponentInParent<IDamageable>();
            if (enemy != null && slamHit.Add(enemy)) enemy.TakeDamage(SlamDamage);
        }
    }

    private void Land()
    {
        slamming = false;
        nextSlamTime = Time.time + SlamCooldown;
        rb2d.linearVelocity = Vector2.zero;

        // the ball may be standing on an enemy now: no damage to the player right after landing
        GiveGrace(SlamLandGrace);

        // last hit with the hitbox + damage every enemy in the radius (once each, enemies already hit by the dive are skipped)
        SlamHitboxDamage();
        foreach (var col in Physics2D.OverlapCircleAll(transform.position, SlamRadius))
        {
            var enemy = col.GetComponentInParent<IDamageable>();
            if (enemy != null && slamHit.Add(enemy)) enemy.TakeDamage(SlamDamage);
        }
        slamHit.Clear();

        // shockwave = the VFX prefab from Gamemanager (index 2). The generated ring is only a fallback.
        bool vfxSpawned = Gamemanager.instance != null
            && Gamemanager.instance.ApplyVFX(SlamVFXIndex, transform.position) != null;
        if (!vfxSpawned) ShockwaveRing.Spawn(transform.position, SlamRadius, SlamRingColor);
        CameraShake.Shake(SlamShakeDuration, SlamShakeMagnitude);
        AudioManager.Instance.PlaySlamLand();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, SlamRadius);
        Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.9f);
        Gizmos.DrawWireCube((Vector2)transform.position + SlamHitboxOffset, SlamHitboxSize);   // slam hitbox
    }

    private void Walk(bool grounded, bool wall)
    {
        // Just got hit: let the bounce fly, don't steer yet
        if (Time.time < controlLockUntil) { rb2d.angularVelocity = 0f; return; }

        float input = moveInput;
        // Don't push into a wall while airborne (prevents wall climbing / sticking)
        if (wall && !grounded && input * wallNormalX < 0f) input = 0f;

        // still counts as "on the ground" for a split second, so tiny bumps do not break walking
        bool onGround = grounded
            || (Time.time - lastGroundedTime < 0.08f && Time.time - lastJumpTime > 0.15f);

        if (onGround)
        {
            // GROUND = normal character: speed is set directly (instant start, instant stop)
            Vector2 v = rb2d.linearVelocity;
            v.x = input * MoveSpeed + platformVelocity.x;
            // stick to platforms that move up / down
            if (Mathf.Abs(platformVelocity.y) > 0.01f && v.y <= platformVelocity.y + 0.1f) v.y = platformVelocity.y;
            rb2d.linearVelocity = v;
        }
        else if (Mathf.Abs(input) > 0.01f)
        {
            // AIR = physics: only add a force, momentum is kept
            float vx = rb2d.linearVelocity.x;
            bool belowMax = Mathf.Abs(vx) < MaxAirSpeed;
            bool turningAround = vx * input < 0f;
            if (belowMax || turningAround)
                rb2d.AddForce(Vector2.right * input * AirForce * (turningAround ? AirBrakeMultiplier : 1f));
        }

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

        DetachFromPlatform();   // jump off = un-parent first
        rb2d.AddForce(Vector2.up * JumpForce, ForceMode2D.Impulse);
        lastJumpTime = Time.time;
        AudioManager.Instance.PlayJump();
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
                touchingGroundTransform = collision.rigidbody != null ? collision.rigidbody.transform : collision.collider.transform;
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
        slamming = false;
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
        slamming = false;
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

    private bool SlamPressed()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.RightControl);
#elif ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.leftCtrlKey.wasPressedThisFrame || k.rightCtrlKey.wasPressedThisFrame);
#else
        return false;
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
