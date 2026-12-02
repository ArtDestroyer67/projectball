using UnityEngine;

public class TriggerActive : MonoBehaviour
{
    public GameObject[] objectsToActive;
    public bool isActive;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            for (int i = 0; i < objectsToActive.Length; i++) {
                objectsToActive[i].gameObject.SetActive(isActive);
            }
            Destroy(gameObject);
        }

    }
}
