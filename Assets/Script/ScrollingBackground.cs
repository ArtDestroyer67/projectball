using UnityEngine;
using UnityEngine.UI;

// Endless scrolling background for UI. Put it on a full-screen RawImage that uses a SEAMLESS texture.
// The texture is tiled (wrap mode Repeat) and its UV offset moves every frame, so it loops forever.
[RequireComponent(typeof(RawImage))]
public class ScrollingBackground : MonoBehaviour
{
    [Tooltip("Texture repeats per second (x = sideways, y = up/down). Negative = other direction")]
    public Vector2 scrollSpeed = new Vector2(0.05f, 0.03f);
    [Tooltip("How many tiles fit across the screen width")]
    public float tilesAcross = 4f;
    [Tooltip("Keep tiles square instead of stretching them to the screen shape")]
    public bool keepTilesSquare = true;

    private RawImage image;
    private RectTransform rt;
    private Vector2 offset;

    private void Awake()
    {
        image = GetComponent<RawImage>();
        rt = transform as RectTransform;
        if (image.texture != null) image.texture.wrapMode = TextureWrapMode.Repeat;
    }

    private void Update()
    {
        if (image == null || image.texture == null) return;

        float w = Mathf.Max(0.01f, tilesAcross);
        float h = w;
        if (keepTilesSquare && rt != null && rt.rect.width > 1f)
        {
            float screenAspect = rt.rect.height / rt.rect.width;
            float texAspect = image.texture.width / (float)image.texture.height;
            h = w * screenAspect * texAspect;
        }

        // unscaled time -> keeps scrolling even if Time.timeScale = 0
        offset += scrollSpeed * Time.unscaledDeltaTime;
        offset.x = Mathf.Repeat(offset.x, 1f);
        offset.y = Mathf.Repeat(offset.y, 1f);

        image.uvRect = new Rect(offset.x, offset.y, w, h);
    }
}
