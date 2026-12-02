using UnityEngine;

public class TriggerWin : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) {
            Gamemanager.instance.Win();   // Week11: แจ้ง Gamemanager ให้ UI โชว์ Win
            Player p = collision.GetComponent<Player>();
            Rigidbody2D rb2d = p.GetComponent<Rigidbody2D>();

            rb2d.Sleep();
            rb2d.bodyType = RigidbodyType2D.Kinematic;
            p.enabled = false;
        }
    }
}
