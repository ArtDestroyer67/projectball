using UnityEngine;
using UnityEngine.UI;

public class BossHealthBar : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform leftFill, rightFill, leftChip, rightChip;
    public Text nameText;

    private BossHand left, right;
    private float leftShown = 1f, rightShown = 1f, leftChipValue = 1f, rightChipValue = 1f;
    private float fade;
    private bool visible;

    public void Init(string bossName, BossHand leftHand, BossHand rightHand)
    {
        left = leftHand;
        right = rightHand;
        if (nameText != null) nameText.text = bossName;
    }

    public void Show(bool show) { visible = show; }

    private void Awake()
    {
        if (group != null) group.alpha = 0f;
    }

    private void Update()
    {
        if (group == null || leftFill == null || rightFill == null || leftChip == null || rightChip == null) return;

        fade = Mathf.MoveTowards(fade, visible ? 1f : 0f, Time.unscaledDeltaTime * 2f);
        group.alpha = fade;
        if (fade <= 0f) return;

        float l = Value(left), r = Value(right);
        leftShown = Mathf.MoveTowards(leftShown, l, Time.deltaTime * 2f);
        rightShown = Mathf.MoveTowards(rightShown, r, Time.deltaTime * 2f);
        leftChipValue = Mathf.MoveTowards(leftChipValue, leftShown, Time.deltaTime * 0.5f);
        rightChipValue = Mathf.MoveTowards(rightChipValue, rightShown, Time.deltaTime * 0.5f);

        leftFill.anchorMax = new Vector2(leftShown, 1f);
        leftChip.anchorMax = new Vector2(leftChipValue, 1f);
        rightFill.anchorMin = new Vector2(1f - rightShown, 0f);
        rightChip.anchorMin = new Vector2(1f - rightChipValue, 0f);
    }

    private static float Value(BossHand hand)
    {
        return (hand == null || hand.IsDead) ? 0f : hand.Health01;
    }
}
