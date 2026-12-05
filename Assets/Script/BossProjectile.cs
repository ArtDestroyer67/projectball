using System.Collections.Generic;
using UnityEngine;

// Boss bullet: flies straight and sways sideways like a sine wave (Contra style).
// Bullets are pooled (reused) so shooting does not create garbage.
[RequireComponent(typeof(Rigidbody2D))]
public class BossProjectile : MonoBehaviour
{
    private static readonly Stack<BossProjectile> pool = new Stack<BossProjectile>();
    private static Sprite circleSprite;

    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private CircleCollider2D col;
    private Vector2 origin, dir, perp;
    private float speed, swayAmount, swayFrequency, swaySign, age, life;
    private int damage;

    public static BossProjectile Spawn(Vector2 position, Vector2 direction, float speed, int damage,
        float swayAmount, float swayFrequency, float swaySign, float lifetime, float size, Color color, Sprite sprite = null, bool rotateToDirection = true)
    {
        BossProjectile p = null;
        while (pool.Count > 0 && p == null) p = pool.Pop();   // skip objects destroyed by a scene change
        if (p == null) p = Create();

        p.origin = position;
        p.dir = direction.normalized;
        p.perp = new Vector2(-p.dir.y, p.dir.x);
        p.speed = speed;
        p.damage = damage;
        p.swayAmount = swayAmount;
        p.swayFrequency = swayFrequency;
        p.swaySign = swaySign;
        p.life = lifetime;
        p.age = 0f;

        p.sr.sprite = sprite != null ? sprite : GetCircle();
        p.sr.color = color;
        p.transform.localScale = Vector3.one * size;
        p.transform.position = position;
        // hitbox follows the sprite size; sprite faces the way it flies
        p.col.radius = sprite != null ? Mathf.Min(sprite.bounds.extents.x, sprite.bounds.extents.y) * 0.9f : 0.4f;
        float angle = (sprite != null && rotateToDirection) ? Mathf.Atan2(p.dir.y, p.dir.x) * Mathf.Rad2Deg : 0f;
        p.transform.rotation = Quaternion.Euler(0f, 0f, angle);
        p.gameObject.SetActive(true);
        p.rb.position = position;
        return p;
    }

    private static BossProjectile Create()
    {
        var go = new GameObject("BossProjectile");
        go.SetActive(false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 20;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.4f;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        var p = go.AddComponent<BossProjectile>();
        p.rb = rb;
        p.col = col;
        p.sr = sr;
        return p;
    }

    private static Sprite GetCircle()
    {
        if (circleSprite != null) return circleSprite;
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float r = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01((1f - d) * 4f);   // soft edge
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return circleSprite;
    }

    private void FixedUpdate()
    {
        age += Time.fixedDeltaTime;
        Vector2 pos = origin + dir * (speed * age)
                    + perp * (Mathf.Sin(age * swayFrequency) * swayAmount * swaySign);
        rb.MovePosition(pos);
        if (age >= life) Release();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            Player player = other.GetComponentInParent<Player>();
            if (player != null && player.IsInvincible) return;   // same rule as CollisionDamage

            var gm = Gamemanager.instance;
            if (gm != null)
            {
                bool isDeath = gm.TakeDamage(damage);
                if (isDeath) Destroy(other.gameObject);
                else if (player != null) player.Hurt(transform.position);
            }
            Release();
        }
        else if (!other.isTrigger && other.GetComponentInParent<BossHand>() == null
                 && other.GetComponentInParent<BossController>() == null)
        {
            Release();   // hit the ground / a wall
        }
    }

    private void Release()
    {
        if (!gameObject.activeSelf) return;
        gameObject.SetActive(false);
        pool.Push(this);
    }
}
