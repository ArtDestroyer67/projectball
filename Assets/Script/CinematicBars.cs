using UnityEngine;
using UnityEngine.UI;

// Black borders that slide in from the top and bottom (boss intro, cutscenes).
//   CinematicBars.Show(true);    // slide in
//   CinematicBars.Show(false);   // slide out
// Builds itself when first used. Uses unscaled time.
public class CinematicBars : MonoBehaviour
{
    private static CinematicBars instance;
    private static CinematicBars Instance
    {
        get
        {
            if (instance == null) instance = FindFirstObjectByType<CinematicBars>();
            if (instance == null) instance = new GameObject("CinematicBars").AddComponent<CinematicBars>();
            return instance;
        }
    }

    public static void Show(bool show, float duration = 0.8f)
    {
        Instance.SetTarget(show ? 1f : 0f, duration);
    }

    [Tooltip("Height of one bar as a fraction of the screen")]
    public float barHeight = 0.13f;

    private RectTransform top, bottom;
    private float t, targetT, speed = 1f;

    private void Awake()
    {
        if (instance == null) instance = this;
        Build();
        enabled = false;
    }

    private void OnDestroy() { if (instance == this) instance = null; }

    private void SetTarget(float target, float duration)
    {
        if (top == null) Build();
        targetT = target;
        speed = 1f / Mathf.Max(0.01f, duration);
        enabled = true;
    }

    private void Update()
    {
        t = Mathf.MoveTowards(t, targetT, speed * Time.unscaledDeltaTime);
        float h = Mathf.SmoothStep(0f, barHeight, t);
        top.anchorMin = new Vector2(0f, 1f - h);
        bottom.anchorMax = new Vector2(1f, h);
        if (Mathf.Approximately(t, targetT)) enabled = false;   // idle = no cost
    }

    private void Build()
    {
        if (top != null) return;
        var canvasGO = new GameObject("Bars Canvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        top = MakeBar("Top", canvasGO.transform);
        top.anchorMin = new Vector2(0f, 1f);
        top.anchorMax = Vector2.one;
        bottom = MakeBar("Bottom", canvasGO.transform);
        bottom.anchorMin = Vector2.zero;
        bottom.anchorMax = new Vector2(1f, 0f);
    }

    private static RectTransform MakeBar(string name, Transform parent)
    {
        var rt = UIBuilder.NewRect(name, parent);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
        return rt;
    }
}
