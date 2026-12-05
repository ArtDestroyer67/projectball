using UnityEngine;

public class KeyPickup : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        var gm = Gamemanager.instance;
        if (gm != null) gm.CollectKey();
        else AudioManager.Instance.PlayKey();

        Destroy(gameObject);
    }
}
