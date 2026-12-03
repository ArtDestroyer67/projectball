using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Player : MonoBehaviour
{
    private Rigidbody2D rb2d;
    private PoleAbility pole;

    [Header("Ground movement (rolling)")]
    public float Speed = 1.5f;
    [Tooltip("Extra torque multiplier when pressing the opposite direction")]
    public float TurnBoost = 4f;
    [Tooltip("Rolling stops adding torque once the ball is this fast sideways")]
    public float MaxGroundSpeed = 8f;

    [Header("Jump")]
    public float JumpForce = 3;
    [Tooltip("Grace time after leaving the ground in which a jump is still allowed")]
    public float CoyoteTime = 0.1f;
    [Tooltip("Minimum time between two jumps")]
    public float JumpCooldown = 0.2f;

    [Header("Air control")]
    [Tooltip("Sideways push while in the air")]
    public float AirMoveForce = 8f;
    [Tooltip("Air force stops pushing once the ball is this fast sideways")]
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
        if (wall && !grounded)
        {
            rb2d.angularVelocity = 0f;
            if (input * wallNormalX < 0f) input = 0f;
        }

        float torque = -input * Speed;
        bool changingDirection = input * rb2d.angularVelocity > 0f;
        if (changingDirection) torque *= TurnBoost;
        float sidewaysSpeed = rb2d.linearVelocity.x;
        bool tooFast = Mathf.Abs(sidewaysSpeed) >= MaxGroundSpeed && Mathf.Sign(sidewaysSpeed) == Mathf.Sign(input);
        if (grounded && !tooFast) rb2d.AddTorque(torque);

        if (!grounded && input != 0f)
        {
            float vx = rb2d.linearVelocity.x;
            bool belowMax = Mathf.Abs(vx) < MaxAirSpeed;
            bool turningAround = Mathf.Sign(vx) != Mathf.Sign(input);
            if (belowMax || turningAround)
                rb2d.AddForce(Vector2.right * input * AirMoveForce);
        }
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
