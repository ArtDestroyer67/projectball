using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(CollisionDamage))]
public class EnemyWander : MonoBehaviour, IDamageable
{
    public float speed = 1.5f;
    public Vector2 wanderDistanceRandom = new Vector2(0,2);
    public float waitTime = 1f;
    public int maxHealth = 3;
    public GameObject BloodVFX;
    [Tooltip("Score given to the player when this enemy dies")]
    public int scoreOnDeath = 10;
    public SpriteRenderer spriteRenderer;
    public bool spriteFacesRight = true;

    private Rigidbody2D rb2d;
    private int health;
    private float startX;
    private int direction = 1;
    private bool waiting;
    private float wanderDistance;

    void Start()
    {
        rb2d = GetComponent<Rigidbody2D>();
        health = maxHealth;
        startX = transform.position.x;
        direction = Random.value < 0.5f ? -1 : 1;
        wanderDistance = Random.Range(wanderDistanceRandom.x, wanderDistanceRandom.y);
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
        wanderDistance = Random.Range(wanderDistanceRandom.x, wanderDistanceRandom.y);
        waiting = true;
        yield return new WaitForSeconds(waitTime);
        direction = -direction;
        waiting = false;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckWall(collision);
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        CheckWall(collision);
    }

    private void CheckWall(Collision2D collision)
    {
        if (waiting || collision.collider.CompareTag("Player")) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            Vector2 normal = collision.GetContact(i).normal;
            if (Mathf.Abs(normal.y) < 0.5f && normal.x * direction < -0.5f)
            {
                direction = -direction;
                return;
            }
        }
    }

    public bool TakeDamage(int amount)
    {
        health -= amount;
        if (health > 0)
        {
            AudioManager.Instance.PlayHit();      // hurt but alive
            return false;
        }

        AudioManager.Instance.PlaySplat();         // killed = gore splat
        Gamemanager.instance.ApplyVFX(0,gameObject);
        if (scoreOnDeath > 0) Gamemanager.instance.UpdateScore(scoreOnDeath);
        Destroy(gameObject);
        return true;
    }
}
