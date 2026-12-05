using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BossHealthBarSetup
{
    [MenuItem("Tools/Boss Health Bar/Build In Open Scene")]
    public static void Build()
    {
        var boss = Object.FindFirstObjectByType<BossController>(FindObjectsInactive.Include);
        if (boss == null)
        {
            Debug.LogWarning("Boss Health Bar: no BossController in the open scene.");
            return;
        }

        var existing = Object.FindFirstObjectByType<BossHealthBar>(FindObjectsInactive.Include);
        if (existing != null)
        {
            Undo.RecordObject(boss, "Assign health bar");
            boss.healthBar = existing;
            EditorUtility.SetDirty(boss);
            Debug.Log("Boss Health Bar: already exists, assigned to the BossController.");
            return;
        }

        var root = new GameObject("Boss Health Bar", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        Undo.RegisterCreatedObjectUndo(root, "Create Boss Health Bar");
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;

        var frame = NewRect("Frame", root.transform);
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 1f);
        frame.anchoredPosition = new Vector2(0f, -40f);
        frame.sizeDelta = new Vector2(1000f, 44f);
        Paint(frame, new Color(0f, 0f, 0f, 0.85f));

        var inner = NewRect("Inner", frame);
        Stretch(inner);
        inner.offsetMin = new Vector2(5f, 5f);
        inner.offsetMax = new Vector2(-5f, -5f);

        var leftHalf = Half("Left Half", inner, true);
        var rightHalf = Half("Right Half", inner, false);
        var leftChip = Fill("Chip", leftHalf, new Color(1f, 0.85f, 0.2f));
        var leftFill = Fill("Fill", leftHalf, new Color(0.85f, 0.1f, 0.1f));
        var rightChip = Fill("Chip", rightHalf, new Color(1f, 0.85f, 0.2f));
        var rightFill = Fill("Fill", rightHalf, new Color(0.85f, 0.1f, 0.1f));

        var mid = NewRect("Divider", inner);
        mid.anchorMin = new Vector2(0.5f, 0f);
        mid.anchorMax = new Vector2(0.5f, 1f);
        mid.sizeDelta = new Vector2(4f, 0f);
        Paint(mid, Color.black);

        var nameRt = NewRect("Name", root.transform);
        nameRt.anchorMin = nameRt.anchorMax = nameRt.pivot = new Vector2(0.5f, 1f);
        nameRt.anchoredPosition = new Vector2(0f, -100f);
        nameRt.sizeDelta = new Vector2(800f, 50f);
        var nameText = nameRt.gameObject.AddComponent<Text>();
        nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        nameText.text = boss.bossName;
        nameText.fontSize = 36;
        nameText.fontStyle = FontStyle.Bold;
        nameText.alignment = TextAnchor.MiddleCenter;
        nameText.color = new Color(1f, 0.9f, 0.85f);
        nameText.raycastTarget = false;
        nameText.horizontalOverflow = HorizontalWrapMode.Overflow;
        nameText.verticalOverflow = VerticalWrapMode.Overflow;
        var shadow = nameRt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);

        var bar = root.AddComponent<BossHealthBar>();
        bar.group = group;
        bar.leftFill = leftFill;
        bar.rightFill = rightFill;
        bar.leftChip = leftChip;
        bar.rightChip = rightChip;
        bar.nameText = nameText;

        Undo.RecordObject(boss, "Assign health bar");
        boss.healthBar = bar;
        EditorUtility.SetDirty(boss);
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Boss Health Bar: created and assigned to the BossController. Save the scene.");
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static RectTransform Half(string name, RectTransform parent, bool isLeft)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = new Vector2(isLeft ? 0f : 0.5f, 0f);
        rt.anchorMax = new Vector2(isLeft ? 0.5f : 1f, 1f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private static RectTransform Fill(string name, RectTransform parent, Color color)
    {
        var rt = NewRect(name, parent);
        Stretch(rt);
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
