using System.Collections.Generic;
using UnityEngine;

public enum PoleType
{
    Red_Dash,      // straight line, no gravity
    Green_Impulse  // impulse with gravity, arc passes through the pole
}

/// <summary>
/// Put this on an empty GameObject (or use  GameObject > Slash Ball > Red/Green Pole ).
/// At runtime it builds its own body + crosshair sprite, so it works with zero art.
/// Want your own art? Drag sprites into Pole Sprite / Crosshair Sprite.
/// The crosshair is always visible (dim + slow spin) and gets bright, big and fast when hovered.
/// </summary>
public class GrapplePole : MonoBehaviour
{
    public static readonly List<GrapplePole> All = new List<GrapplePole>();

    public PoleType type = PoleType.Red_Dash;

    [Header("Look (empty = auto-generated)")]
    public Sprite poleSprite;
    public Sprite crosshairSprite;
    public float poleRadius = 0.3f;
    public float crosshairSize = 1.3f;
    public string sortingLayerName = "Default";
    public int sortingOrder = 20;

    [Header("Crosshair feedback")]
    [Range(0f, 1f)] public float idleAlpha = 0.5f;
    public float idleSpin = 25f;      // deg/sec
    public float hoverSpin = 180f;    // deg/sec
    public float hoverScale = 1.35f;

    public bool IsHovered { get; private set; }
    public Color PoleColor => type == PoleType.Red_Dash
        ? new Color(1f, 0.15f, 0.15f, 1f)
        : new Color(0.2f, 0.9f, 0.3f, 1f);

    SpriteRenderer body;
    SpriteRenderer cross;
    float spinAngle;
    static Sprite fallbackCircle, fallbackCrosshair;

    void OnEnable()  { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Awake()
    {
        BuildVisuals();
    }

    void BuildVisuals()
    {
        body = GetComponent<SpriteRenderer>();
        if (body == null) body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = poleSprite != null ? poleSprite : GetCircleSprite();
        body.color = PoleColor;
        body.sortingLayerName = sortingLayerName;
        body.sortingOrder = sortingOrder;
        if (poleSprite == null) transform.localScale = Vector3.one; // generated sprite is 1 unit wide
        SetBodySize();

        var child = transform.Find("Crosshair");
        if (child == null)
        {
            child = new GameObject("Crosshair").transform;
            child.SetParent(transform, false);
        }
        cross = child.GetComponent<SpriteRenderer>();
        if (cross == null) cross = child.gameObject.AddComponent<SpriteRenderer>();
        cross.sprite = crosshairSprite != null ? crosshairSprite : GetCrosshairSprite();
        cross.sortingLayerName = sortingLayerName;
        cross.sortingOrder = sortingOrder + 1;
        ApplyCrosshair(0f);
    }

    void SetBodySize()
    {
        // generated circle = 1 unit across; custom sprites are scaled to the same diameter
        float w = body.sprite.bounds.size.x;
        float s = (poleRadius * 2f) / Mathf.Max(0.0001f, w);
        body.transform.localScale = new Vector3(s, s, 1f);
    }

    public void SetHovered(bool value) { IsHovered = value; }

    void Update()
    {
        if (cross == null) return;
        float dt = Time.unscaledDeltaTime;
        spinAngle += (IsHovered ? hoverSpin : idleSpin) * dt;
        ApplyCrosshair(Time.unscaledTime);
    }

    void ApplyCrosshair(float t)
    {
        // crosshair is a child, so cancel the parent scale to keep a fixed world size
        float parentScale = Mathf.Max(0.0001f, transform.lossyScale.x);
        float w = Mathf.Max(0.0001f, cross.sprite.bounds.size.x);
        float size = crosshairSize;
        if (IsHovered) size *= hoverScale + 0.08f * Mathf.Sin(t * 12f);
        float s = size / w / parentScale;
        cross.transform.localScale = new Vector3(s, s, 1f);
        cross.transform.localRotation = Quaternion.Euler(0f, 0f, spinAngle);

        Color c = Color.Lerp(PoleColor, Color.white, IsHovered ? 0.55f : 0.25f);
        c.a = IsHovered ? 1f : idleAlpha;
        cross.color = c;
    }

    void OnValidate()
    {
        if (body != null) body.color = PoleColor;
    }

    void OnDrawGizmos()
    {
        // so poles are visible/selectable in the Scene view even before Play
        Gizmos.color = PoleColor;
        Gizmos.DrawWireSphere(transform.position, poleRadius);
        float r = crosshairSize * 0.5f;
        Gizmos.DrawLine(transform.position + Vector3.left * r, transform.position + Vector3.right * r);
        Gizmos.DrawLine(transform.position + Vector3.down * r, transform.position + Vector3.up * r);
    }

    // ---------------- generated sprites ----------------
    static Sprite GetCircleSprite()
    {
        if (fallbackCircle != null) return fallbackCircle;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) / (size - 1) * 2f - Vector2.one;
                float a = Mathf.Clamp01((1f - p.magnitude) / 0.06f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        fallbackCircle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackCircle;
    }

    // ring + 4 ticks + center dot
    static Sprite GetCrosshairSprite()
    {
        if (fallbackCrosshair != null) return fallbackCrosshair;
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) / (size - 1) * 2f - Vector2.one;
                float r = p.magnitude;
                float ring = Mathf.Clamp01((0.045f - Mathf.Abs(r - 0.68f)) / 0.02f);
                float tickV = (Mathf.Abs(p.x) < 0.04f && Mathf.Abs(p.y) > 0.45f && Mathf.Abs(p.y) < 0.97f) ? 1f : 0f;
                float tickH = (Mathf.Abs(p.y) < 0.04f && Mathf.Abs(p.x) > 0.45f && Mathf.Abs(p.x) < 0.97f) ? 1f : 0f;
                float dot = Mathf.Clamp01((0.08f - r) / 0.02f);
                float a = Mathf.Max(Mathf.Max(ring, tickV), Mathf.Max(tickH, dot));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        fallbackCrosshair = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size / 2f);
        return fallbackCrosshair;
    }
}
