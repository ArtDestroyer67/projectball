using UnityEngine;

// วางบนวัตถุกุญแจ (ต้องมี Collider2D แล้วติ๊ก Is Trigger)
// Player (tag "Player") ชน -> เล่นเสียงได้กุญแจ + Gamemanager.HasKey = true + กุญแจหายไป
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
