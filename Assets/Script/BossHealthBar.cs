using UnityEngine;
using UnityEngine.UI;

// Boss health bar. ONE bar split in two halves: left half = left hand, right half = right hand.
// Destroying one hand empties its half, destroying both empties the whole bar.
// Builds its own canvas. A yellow "chip" bar trails behind the red one.
public class BossHealthBar : MonoBehaviour
{
    private BossHand left, right;
    private RectTransform leftFill, rightFill, leftChip, rightChip;
    private CanvasGroup group;
    private float leftShown = 1f, rightShown = 1f, leftChipValue = 1f, rightChipValue = 1f;
    private float fade;
    private bool visible;

    public static BossHealthBar Create(string bossName, BossHand leftHand, BossHand rightHand)
    {
        var bar = new GameObject("Boss Health Bar").AddComponent<BossHealthBar>();
        bar.left = leftHand;
        bar.right = rightHand;
        bar.Build(bossName);
        return bar;
    }

    public void Show(bool show) { visible = show; }

    private void Update()
    {
        fade = Mathf.MoveTowards(fade, visible ? 1f : 0f, Time.unscaledDeltaTime * 2f);
        group.alpha = fade;
        if (fade <= 0f) return;

        float l = Value(left), r = Value(right);
        leftShown = Mathf.MoveTowards(leftShown, l, Time.deltaTime * 2f);
        rightShown = Mathf.MoveTowards(rightShown, r, Time.deltaTime * 2f);
        leftChipValue = Mathf.MoveTowards(leftChipValue, leftShown, Time.deltaTime * 0.5f);
        rightChipValue = Mathf.MoveTowards(rightChipValue, rightShown, Time.deltaTime * 0.5f);

        // left half fills from the left edge, right half from the right edge
        leftFill.anchorMax = new Vector2(leftShown, 1f);
        leftChip.anchorMax = new Vector2(leftChipValue, 1f);
        rightFill.anchorMin = new Vector2(1f - rightShown, 0f);
        rightChip.anchorMin = new Vector2(1f - rightChipValue, 0f);
    }

    private static float Value(BossHand hand)
    {
        return (hand == null || hand.IsDead) ? 0f : hand.Health01;
    }

    private void Build(string bossName)
    {
        var canvasGO = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        group = canvasGO.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        var frame = UIBuilder.NewRect("Frame", canvasGO.transform);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 1f);
        frame.anchoredPosition = new Vector2(0f, -40f);
        frame.sizeDelta = new Vector2(1000f, 44f);
        Paint(frame, new Color(0f, 0f, 0f, 0.85f));

        var inner = UIBuilder.NewRect("Inner", frame);
        UIBuilder.Stretch(inner);
        inner.offsetMin = new Vector2(5f, 5f);
        inner.offsetMax = new Vector2(-5f, -5f);

        var leftHalf = Half("Left Half", inner, true);
        var rightHalf = Half("Right Half", inner, false);
        leftChip = Fill("Chip", leftHalf, new Color(1f, 0.85f, 0.2f));
        leftFill = Fill("Fill", leftHalf, new Color(0.85f, 0.1f, 0.1f));
        rightChip = Fill("Chip", rightHalf, new Color(1f, 0.85f, 0.2f));
        rightFill = Fill("Fill", rightHalf, new Color(0.85f, 0.1f, 0.1f));

        // thin divider in the middle
        var mid = UIBuilder.NewRect("Divider", inner);
        mid.anchorMin = new Vector2(0.5f, 0f);
        mid.anchorMax = new Vector2(0.5f, 1f);
        mid.sizeDelta = new Vector2(4f, 0f);
        Paint(mid, Color.black);

        var title = UIBuilder.MakeText(canvasGO.transform, "Name", bossName, 36, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(800f, 50f));
        title.color = new Color(1f, 0.9f, 0.85f);
    }

    private static RectTransform Half(string name, RectTransform parent, bool isLeft)
    {
        var rt = UIBuilder.NewRect(name, parent);
        rt.anchorMin = new Vector2(isLeft ? 0f : 0.5f, 0f);
        rt.anchorMax = new Vector2(isLeft ? 0.5f : 1f, 1f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static RectTransform Fill(string name, RectTransform parent, Color color)
    {
        var rt = UIBuilder.NewRect(name, parent);
        UIBuilder.Stretch(rt);
        Paint(rt, color);
        return rt;
    }

    private static void Paint(RectTransform rt, Color c)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = false;
    }
}
