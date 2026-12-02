using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class Player : MonoBehaviour
{
    private Rigidbody2D rb2d;

    public float Speed = 1.5f;
    public float JumpForce = 3;

    void Start()
    {
        rb2d = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        // หยุดควบคุมตอน Pause / จบเกม
        var gm = Gamemanager.instance;
        if (gm != null && (gm.isPaused || gm.isEndGame)) return;

        Walk();
        Jump();
    }

    private void Jump()
    {
        if (JumpPressed())
        {
            rb2d.AddForce(Vector2.up * JumpForce, ForceMode2D.Impulse);
            Debug.Log("Jump");
        }
    }

    private void Walk()
    {
        float h = GetHorizontal();
        rb2d.AddTorque(-h * Speed);
    }

    public void ResetRigibody()
    {
        rb2d.Sleep();
    }

    // ---- รองรับทั้ง Input Manager เดิม และ Input System ใหม่ (Unity 6) ----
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
