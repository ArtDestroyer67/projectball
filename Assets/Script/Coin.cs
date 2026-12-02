using UnityEngine;

public class Coin : MonoBehaviour
{
    public int score = 1;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) {
            Gamemanager.instance.UpdateScore(score);
            Destroy(gameObject);
        }
    }
}
