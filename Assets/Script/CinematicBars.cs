using UnityEngine;
using UnityEngine.UI;

public class CinematicBars : MonoBehaviour
{
    private const float BarHeight = 0.13f;

    private static CinematicBars instance;
    private RectTransform top, bottom;
    private float t, target, speed = 1f;

    public static void Show(bool show, float duration = 0.8f)
    {
        if (instance == null) instance = new GameObject("CinematicBars").AddComponent<CinematicBars>();
        instance.target = show ? 1f : 0f;
        instance.speed = 1f / Mathf.Max(0.01f, duration);
    }

    private void Awake()
    {
        var canvasGO = new GameObject("Bars Canvas", typeof(Canvas));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        top = MakeBar(canvasGO.transform, new Vector2(0f, 1f), Vector2.one);
        bottom = MakeBar(canvasGO.transform, Vector2.zero, new Vector2(1f, 0f));
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Update()
    {
        t = Mathf.MoveTowards(t, target, speed * Time.unscaledDeltaTime);
        float h = Mathf.SmoothStep(0f, BarHeight, t);
        top.anchorMin = new Vector2(0f, 1f - h);
        bottom.anchorMax = new Vector2(1f, h);
    }

    private static RectTransform MakeBar(Transform parent, Vector2 min, Vector2 max)
    {
        var go = new GameObject("Bar", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
        return rt;
    }
}
