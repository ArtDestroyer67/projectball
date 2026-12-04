using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Player : MonoBehaviour
{
    private Rigidbody2D rb2d;
    private PoleAbility pole;

    [Header("Ground movement (walking)")]
    [Tooltip("Walking speed in units per second")]
    public float WalkSpeed = 5f;
    [Tooltip("How fast the character reaches walking speed on the ground")]
    public float GroundAcceleration = 60f;
    [Tooltip("How fast the character stops when no key is pressed on the ground")]
    public float GroundDeceleration = 80f;

    [Header("Jump")]
    public float JumpForce = 3;
    [Tooltip("Grace time after leaving the ground in which a jump is still allowed")]
    public float CoyoteTime = 0.1f;
    [Tooltip("Minimum time between two jumps")]
    public float JumpCooldown = 0.2f;

    [Header("Air control")]
    [Tooltip("How fast the character changes sideways speed in the air")]
    public float AirAcceleration = 30f;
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
    public SpriteRenderer spriteRenderer;
    private float invincibleUntil = -10f;

    private bool HurtActive { get { return Time.time < invincibleUntil; } }
    public bool IsInvincible { get { return HurtActive || (pole != null && pole.IsDashing); } }

    void Start()
    {
        rb2d = GetComponent<Rigidbody2D>();
        // Walking character: never tumble, stay upright
        rb2d.freezeRotation = true;
        rb2d.angularVelocity = 0f;
        transform.rotation = Quaternion.identity;

        // Walking uses velocity directly, so remove friction (no sticking to walls or ceilings)
        var noFriction = new PhysicsMaterial2D("PlayerWalk") { friction = 0f, bounciness = 0f };
        rb2d.sharedMaterial = noFriction;
        foreach (var col in GetComponents<Collider2D>()) col.sharedMaterial = noFriction;

        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        pole = GetComponent<PoleAbility>();
        if (pole == null) pole = gameObject.AddComponent<PoleAbility>();
    }

    void Update()
    {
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
        float input = moveInput;
        // Don't push into a wall while airborne (prevents wall climbing / sticking)
        if (wall && !grounded && input * wallNormalX < 0f) input = 0f;

        Vector2 v = rb2d.linearVelocity;

        if (grounded)
        {
            float target = input * WalkSpeed;
            float rate = Mathf.Abs(input) > 0.01f ? GroundAcceleration : GroundDeceleration;
            v.x = Mathf.MoveTowards(v.x, target, rate * Time.fixedDeltaTime);
        }
        else if (Mathf.Abs(input) > 0.01f)
        {
            float target = input * MaxAirSpeed;
            // Allow steering in the air, but don't brake momentum from dashes / bounces
            bool belowMax = Mathf.Abs(v.x) < MaxAirSpeed;
            bool turningAround = Mathf.Sign(v.x) != Mathf.Sign(input);
            if (belowMax || turningAround)
                v.x = Mathf.MoveTowards(v.x, target, AirAcceleration * Time.fixedDeltaTime);
        }

        rb2d.linearVelocity = v;

        // Keep upright every frame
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
