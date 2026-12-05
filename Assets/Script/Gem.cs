using UnityEngine;

public class Gem : MonoBehaviour
{
    public Color gemColor = new Color(0.25f, 0.9f, 1f);
    [Tooltip("Floating up/down distance")]
    public float bobHeight = 0.12f;
    public float bobSpeed = 2f;

    private Vector3 startPos;
    private float phase;

    private void Awake()
    {
        EnsureSetup();
        startPos = transform.position;
        phase = Random.value * 6.28f;
    }

    public void EnsureSetup()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
        if (sr.sprite == null)
        {
            sr.sprite = ProceduralSprites.Gem();
            sr.color = gemColor;
            sr.sortingOrder = 5;
        }

        var col = GetComponent<Collider2D>();
        if (col == null)
        {
            var c = gameObject.AddComponent<CircleCollider2D>();
            c.radius = 0.4f;
            col = c;
        }
        col.isTrigger = true;
    }

    private void Update()
    {
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed + phase) * bobHeight);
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
