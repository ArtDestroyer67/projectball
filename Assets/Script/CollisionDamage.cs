using UnityEngine;

public class CollisionDamage : MonoBehaviour
{
    public int damage = 1;
    public GameObject BloodVFX;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Hit(collision);
    }

    private void OnTriggerStay2D(Collider2D collision)
    {
        Hit(collision);
    }

    private void Hit(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        Player player = collision.GetComponentInParent<Player>();
        if (player != null && player.IsInvincible) return;

        bool isDeath = Gamemanager.instance.TakeDamage(damage);

        if (BloodVFX != null) Instantiate(BloodVFX, collision.transform.position, Quaternion.identity);
        if (isDeath)
        {
            Destroy(collision.gameObject);
        }
        else if (player != null)
        {
            player.Hurt(transform.position);
        }
    }
}
