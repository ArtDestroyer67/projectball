using UnityEngine;

public class TriggerCheckPoint : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player")) {
            Vector3 point = transform.position;
            Gamemanager.instance.SaveRespaenPoint(point);
        }
        
    }
}
