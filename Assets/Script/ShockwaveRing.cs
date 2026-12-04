using UnityEngine;

// Expanding, fading ring (used by the ground slam). Spawned from code, destroys itself.
public class ShockwaveRing : MonoBehaviour
{
    private float radius;
    private float duration = 0.3f;
    private float age;
    private Color color;
    private SpriteRenderer sr;

    public static void Spawn(Vector3 position, float radius, Color color)
    {
        var go = new GameObject("Shockwave Ring");
        go.transform.position = position;
        var ring = go.AddComponent<ShockwaveRing>();
        ring.radius = radius;
        ring.color = color;
        ring.sr = go.AddComponent<SpriteRenderer>();
        ring.sr.sprite = ProceduralSprites.Ring();
        ring.sr.sortingOrder = 50;
        ring.Apply(0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / duration);
        Apply(t);
        if (t >= 1f) Destroy(gameObject);
    }

    private void Apply(float t)
    {
        float eased = 1f - (1f - t) * (1f - t);                 // fast start, slow end
        float diameter = Mathf.Lerp(0.3f, radius * 2f, eased);
        transform.localScale = new Vector3(diameter, diameter, 1f);
        var c = color;
        c.a = color.a * (1f - t);
        sr.color = c;
    }
}
