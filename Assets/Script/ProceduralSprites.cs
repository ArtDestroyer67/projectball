using UnityEngine;

public static class ProceduralSprites
{
    private const int SuperSample = 3;
    private const float TwoPi = Mathf.PI * 2f;

    private static Sprite star;
    private static Sprite gem;

    public static Sprite Star()
    {
        if (star == null) star = ToSprite(StarTexture(128), 128f);
        return star;
    }

    public static Texture2D StarTexture(int size)
    {
        var poly = new Vector2[10];
        for (int k = 0; k < 10; k++)
        {
            float ang = (90f + k * 36f) * Mathf.Deg2Rad;
            float r = (k % 2 == 0) ? 0.95f : 0.40f;
            poly[k] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r + new Vector2(0f, -0.05f);
        }
        return DrawPolygon(size, poly, (x, y) => 1f);
    }

    public static Sprite Gem()
    {
        if (gem == null) gem = ToSprite(GemTexture(128), 128f / 0.7f);
        return gem;
    }

    public static Texture2D GemTexture(int size)
    {
        var poly = new[]
        {
            new Vector2(-0.75f, 0.35f), new Vector2(-0.45f, 0.85f),
            new Vector2(0.45f, 0.85f),  new Vector2(0.75f, 0.35f),
            new Vector2(0f, -0.95f)
        };
        return DrawPolygon(size, poly, (x, y) =>
        {
            if (y > 0.35f) return Mathf.Abs(x) < 0.3f ? 1f : 0.88f;
            return x < 0f ? 0.78f : 0.60f;
        });
    }

    private static Sprite ring;
    public static Sprite Ring()
    {
        if (ring != null) return ring;
        const int size = 256;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(u * u + v * v);

                float a = Mathf.Clamp01((d - 0.78f) / 0.18f) * Mathf.Clamp01((1f - d) / 0.04f);
                px[y * size + x] = new Color(1f, 1f, 1f, a);
            }
        }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        ring = ToSprite(tex, size);
        return ring;
    }

    public static Texture2D SeamlessTexture(int size = 256)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        var dark = new Color(0.06f, 0.01f, 0.03f, 1f);
        var mid = new Color(0.36f, 0.04f, 0.08f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;

                float a = Mathf.Sin(u * TwoPi * 4f) * Mathf.Sin(v * TwoPi * 4f);
                float b = Mathf.Cos((u * 2f + v) * TwoPi);
                float c = Mathf.Sin((u - v * 3f) * TwoPi);
                float n = Mathf.Clamp01(0.5f + 0.28f * a + 0.18f * b + 0.12f * c);

                Color col = Color.Lerp(dark, mid, n * n);

                float g = Mathf.Abs(Mathf.Sin((u + v) * TwoPi * 4f));
                float h = Mathf.Abs(Mathf.Sin((u - v) * TwoPi * 4f));
                if (g < 0.05f || h < 0.05f) col = Color.Lerp(col, Color.black, 0.45f);

                px[y * size + x] = col;
            }
        }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return tex;
    }

    private static Sprite ToSprite(Texture2D tex, float pixelsPerUnit)
    {
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }

    private static Texture2D DrawPolygon(int size, Vector2[] poly, System.Func<float, float, float> shade)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hit = 0;
                for (int sy = 0; sy < SuperSample; sy++)
                for (int sx = 0; sx < SuperSample; sx++)
                {
                    float u = (x + (sx + 0.5f) / SuperSample) / size * 2f - 1f;
                    float v = (y + (sy + 0.5f) / SuperSample) / size * 2f - 1f;
                    if (InPolygon(new Vector2(u, v), poly)) hit++;
                }
                float cx = (x + 0.5f) / size * 2f - 1f;
                float cy = (y + 0.5f) / size * 2f - 1f;
                float s = shade(cx, cy);
                px[y * size + x] = new Color(s, s, s, hit / (float)(SuperSample * SuperSample));
            }
        }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();
        return tex;
    }

    private static bool InPolygon(Vector2 p, Vector2[] poly)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            if (((poly[i].y > p.y) != (poly[j].y > p.y)) &&
                (p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x))
                inside = !inside;
        }
        return inside;
    }
}
