using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CollisionDamage))]
public class EnemyWander : MonoBehaviour
{
    public float speed = 1.5f;
    public float wanderDistance = 3f;
    public float waitTime = 1f;
    public int maxHealth = 3;
    public GameObject BloodVFX;
    public SpriteRenderer spriteRenderer;
    public bool spriteFacesRight = true;

    private Rigidbody2D rb2d;
    private int health;
    private float startX;
    private int direction = 1;
    private bool waiting;

    void Start()
    {
        rb2d = GetComponent<Rigidbody2D>();
        health = maxHealth;
        if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        startX = transform.position.x;
        direction = Random.value < 0.5f ? -1 : 1;
    }

    void FixedUpdate()
    {
        UpdateFlip();

        if (waiting)
        {
            rb2d.linearVelocity = new Vector2(0f, rb2d.linearVelocity.y);
            return;
        }

        float offset = transform.position.x - startX;
        if ((direction > 0 && offset >= wanderDistance) || (direction < 0 && offset <= -wanderDistance))
        {
            StartCoroutine(Turn());
            return;
        }

        rb2d.linearVelocity = new Vector2(direction * speed, rb2d.linearVelocity.y);
    }

    private void UpdateFlip()
    {
        if (spriteRenderer == null) return;
        spriteRenderer.flipX = spriteFacesRight ? direction < 0 : direction > 0;
    }

    private IEnumerator Turn()
    {
        waiting = true;
        yield return new WaitForSeconds(waitTime);
        direction = -direction;
        waiting = false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (Mathf.Abs(collision.GetContact(i).normal.x) > 0.5f && !collision.collider.CompareTag("Player"))
            {
                direction = -direction;
                return;
            }
        }
    }

    public bool TakeDamage(int amount)
    {
        health -= amount;
        if (health > 0) return false;

        if (BloodVFX != null) Instantiate(BloodVFX, transform.position, Quaternion.identity);
        Destroy(gameObject);
        return true;
    }
}
