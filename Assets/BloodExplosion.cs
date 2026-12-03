using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Put this on an EMPTY GameObject (or on a prefab). It auto-creates and configures
/// the ParticleSystem for you, and spawns blood stains on Tilemaps when particles hit.
///
/// Usage:
///   1. Create empty GameObject -> Add Component -> BloodExplosion
///      (ParticleSystem is added and set up automatically)
///   2. Make it a prefab, then call:  Instantiate(bloodPrefab, pos, Quaternion.identity);
///      or call  GetComponent<BloodExplosion>().Play();
///   3. Your Tilemap needs: TilemapRenderer + Tilemap Collider 2D + Composite Collider 2D
///      (+ Sprite Mask if you want stains clipped inside the tiles).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(ParticleSystem))]
public class BloodExplosion : MonoBehaviour
{
    [Header("Particle look (applied by 'Apply Particle Settings')")]
    public int particleCount = 30;
    public Vector2 speed = new Vector2(4f, 9f);          // min / max start speed
    public Vector2 lifetime = new Vector2(0.6f, 1.2f);   // min / max seconds
    public Vector2 size = new Vector2(0.08f, 0.2f);      // min / max particle size
    public float gravity = 2f;                           // gravity modifier
    [Range(0f, 1f)] public float bounce = 0.35f;         // how much it bounces
    public Color particleColorA = new Color(0.55f, 0f, 0f, 1f);
    public Color particleColorB = new Color(0.85f, 0.05f, 0.05f, 1f);
    public bool destroyWhenFinished = true;
    public Material particleMaterial;                    // optional: drag any material here (fixes pink)

    [Header("Blood stain decals")]
    public Sprite[] stainSprites;                        // leave empty = auto-generated blob
    public Vector3 minBloodScale = new Vector3(0.5f, 0.5f, 0.5f);
    public Vector3 maxBloodScale = new Vector3(1f, 1f, 1f);
    public Gradient bloodColors;                         // keep alpha LOW (approx 40-130 / 255)
    [Range(0f, 1f)] public float ratio = 0.34f;          // chance a bounce leaves a stain
    public string sortingLayerName = "Default";
    public int sortingOrder = 10;
    public bool clipInsideSpriteMask = true;             // needs a Sprite Mask on the tilemap

    List<ParticleCollisionEvent> collisionEvents = new List<ParticleCollisionEvent>();
    ParticleSystem particles;
    static Sprite fallbackSprite;

    // ------------------------------------------------------------------
    // Setup
    // ------------------------------------------------------------------

    void Reset()
    {
        // Called when you first add the component in the editor.
        bloodColors = DefaultGradient();
        ApplyParticleSettings();
    }

    void Awake()
    {
        particles = GetComponent<ParticleSystem>();
        if (bloodColors == null) bloodColors = DefaultGradient();
        EnsureMaterial();   // materials created in code are lost on Play, so re-create here
    }

    void EnsureMaterial()
    {
        var rend = GetComponent<ParticleSystemRenderer>();
        if (particleMaterial != null) { rend.sharedMaterial = particleMaterial; return; }

        var m = rend.sharedMaterial;
        bool bad = m == null || m.shader == null || !m.shader.isSupported
                   || m.shader.name.Contains("Error");
        if (bad)
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) rend.sharedMaterial = new Material(shader);
        }
    }

    public void Play()
    {
        particles.Clear();
        particles.Play();
    }

    static Gradient DefaultGradient()
    {
        var g = new Gradient();
        g.SetKeys(
            new[] {
                new GradientColorKey(new Color(0.45f, 0f, 0f), 0f),
                new GradientColorKey(new Color(0.8f, 0.05f, 0.05f), 1f)
            },
            new[] {
                new GradientAlphaKey(0.16f, 0f),   // ~40/255
                new GradientAlphaKey(0.50f, 1f)    // ~130/255
            });
        return g;
    }

    [ContextMenu("Apply Particle Settings")]
    public void ApplyParticleSettings()
    {
        var ps = GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        // ---- Main module ----
        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
        main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
        main.startColor = new ParticleSystem.MinMaxGradient(particleColorA, particleColorB);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        main.stopAction = destroyWhenFinished
            ? ParticleSystemStopAction.Destroy
            : ParticleSystemStopAction.None;

        // ---- Emission: no continuous rate, one burst ----
        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] {
            new ParticleSystem.Burst(0f, (short)Mathf.Max(1, particleCount))
        });

        // ---- Shape: small circle, particles fly outward in 2D ----
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.1f;
        shape.radiusThickness = 1f;
        shape.arc = 360f;

        // ---- Size over lifetime: shrink slowly to nothing ----
        var sol = ps.sizeOverLifetime;
        sol.enabled = true;
        var sizeCurve = new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.7f, 0.8f), new Keyframe(1f, 0f));
        sol.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // ---- Color over lifetime: fade out at the end ----
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = fade;

        // ---- Collision: THE IMPORTANT PART ----
        var coll = ps.collision;
        coll.enabled = true;
        coll.type = ParticleSystemCollisionType.World;
        coll.mode = ParticleSystemCollisionMode.Collision2D;   // 2D game
        coll.quality = ParticleSystemCollisionQuality.High;
        coll.bounce = bounce;
        coll.dampen = 0.2f;
        coll.lifetimeLoss = 0.1f;
        coll.radiusScale = 1f;
        coll.collidesWith = ~0;                                // everything
        coll.sendCollisionMessages = true;                     // REQUIRED for OnParticleCollision

        // ---- Renderer: make sure it is not pink ----
        var rend = ps.GetComponent<ParticleSystemRenderer>();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        EnsureMaterial();
        rend.sortingOrder = sortingOrder + 1;                  // particles above stains
    }

    // ------------------------------------------------------------------
    // Collision -> stain
    // ------------------------------------------------------------------

    void OnParticleCollision(GameObject other)
    {
        if (!other.TryGetComponent(out TilemapRenderer _)) return;

        int count = particles.GetCollisionEvents(other, collisionEvents);
        for (int i = 0; i < count; i++)
        {
            if (Random.value > ratio) continue;
            if (collisionEvents[i].colliderComponent == null) continue;
            if (collisionEvents[i].colliderComponent.gameObject != other) continue;

            Vector3 pos = collisionEvents[i].intersection;
            Color c = bloodColors.Evaluate(Random.value);      // Random.value = float (blog used int = bug)
            Vector3 scale = new Vector3(
                Random.Range(minBloodScale.x, maxBloodScale.x),
                Random.Range(minBloodScale.y, maxBloodScale.y),
                Random.Range(minBloodScale.z, maxBloodScale.z));

            CreateBloodStain(other.transform, pos, c, scale);
        }
    }

    SpriteRenderer CreateBloodStain(Transform parent, Vector3 position, Color color, Vector3 scale)
    {
        var go = new GameObject("Blood Stain");
        var sr = go.AddComponent<SpriteRenderer>();

        sr.sprite = (stainSprites != null && stainSprites.Length > 0)
            ? stainSprites[Random.Range(0, stainSprites.Length)]
            : GetFallbackSprite();
        sr.color = color;
        sr.maskInteraction = clipInsideSpriteMask
            ? SpriteMaskInteraction.VisibleInsideMask
            : SpriteMaskInteraction.None;
        sr.sortingLayerName = sortingLayerName;
        sr.sortingOrder = sortingOrder;

        var t = go.transform;
        t.SetParent(parent);
        position.z = 0f;
        t.position = position;
        t.localScale = scale;
        t.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        return sr;
    }

    // A soft, slightly irregular blob so it works with zero art assets.
    static Sprite GetFallbackSprite()
    {
        if (fallbackSprite != null) return fallbackSprite;

        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        float seed = Random.value * 100f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) / (size - 1) * 2f - Vector2.one;
                float angle = Mathf.Atan2(p.y, p.x);
                float edge = 0.7f + 0.2f * Mathf.PerlinNoise(seed + Mathf.Cos(angle) * 1.5f + 1f,
                                                              seed + Mathf.Sin(angle) * 1.5f + 1f);
                float d = p.magnitude;
                float a = Mathf.Clamp01((edge - d) / 0.15f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        fallbackSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        return fallbackSprite;
    }

    void OnValidate()
    {
        minBloodScale = Vector3.Min(minBloodScale, maxBloodScale);
        if (speed.x > speed.y) speed.x = speed.y;
        if (lifetime.x > lifetime.y) lifetime.x = lifetime.y;
        if (size.x > size.y) size.x = size.y;
    }
}