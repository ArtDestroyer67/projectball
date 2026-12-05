using UnityEngine;

public class Gem : MonoBehaviour
{
    private void Awake()
    {
        EnsureSetup();
    }

    public void EnsureSetup()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();

        var col = GetComponent<Collider2D>();
        if (col == null)
        {
            var c = gameObject.AddComponent<CircleCollider2D>();
            c.radius = 0.4f;
            col = c;
        }
        col.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!collision.CompareTag("Player")) return;

        var gm = Gamemanager.instance;
        if (gm != null) gm.CollectGem();
        else AudioManager.Instance.PlayKey();

        Destroy(gameObject);
    }
}
