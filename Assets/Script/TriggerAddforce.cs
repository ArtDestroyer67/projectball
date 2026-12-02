using UnityEngine;

public class TriggerAddforce : MonoBehaviour
{
    public float Speed = 10;
    public Vector2 direction;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) {
            Debug.Log("Add force");
            Rigidbody2D rb2d = collision.GetComponent<Rigidbody2D>();
            rb2d.AddForce(direction*Speed,ForceMode2D.Impulse);
        }
    }
}
