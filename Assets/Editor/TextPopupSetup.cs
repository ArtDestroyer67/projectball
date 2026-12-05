using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class TextPopupSetup
{
    [MenuItem("Tools/Text Popup/Build Popup Texts In Open Scene")]
    public static void Build()
    {
        var triggers = Object.FindObjectsByType<TextPopupTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        var ids = new List<string>();
        foreach (var t in triggers)
        {
            if (t.mode != TextPopupTrigger.Mode.Show) continue;
            string id = string.IsNullOrEmpty(t.popupId) ? TextPopupManager.DefaultId : t.popupId;
            if (!ids.Contains(id)) ids.Add(id);
        }

        var manager = Object.FindFirstObjectByType<TextPopupManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            var go = new GameObject("TextPopupManager");
            Undo.RegisterCreatedObjectUndo(go, "Create TextPopupManager");
            manager = go.AddComponent<TextPopupManager>();
        }

        var canvasTf = manager.transform.Find("Text Popup Canvas");
        if (canvasTf == null)
        {
            var canvasGO = new GameObject("Text Popup Canvas", typeof(Canvas), typeof(CanvasScaler));
            Undo.RegisterCreatedObjectUndo(canvasGO, "Create Text Popup Canvas");
            canvasGO.transform.SetParent(manager.transform, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasTf = canvasGO.transform;
        }

        Undo.RecordObject(manager, "Assign popup texts");
        int created = 0;
        foreach (var id in ids)
        {
            bool exists = false;
            foreach (var slot in manager.slots)
                if (slot.id == id && slot.text != null) { exists = true; break; }
            if (exists) continue;

            var go = new GameObject("Popup " + id, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create popup text");
            go.transform.SetParent(canvasTf, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 170f);
            rt.sizeDelta = new Vector2(1600f, 300f);

            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 56;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);

            var outline = go.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(3f, -3f);

            var group = go.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            go.SetActive(false);

            manager.slots.RemoveAll(s => s.id == id);
            manager.slots.Add(new TextPopupManager.Slot { id = id, text = text });
            created++;
        }

        EditorUtility.SetDirty(manager);
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("Text Popup: " + created + " text object(s) created, " + ids.Count + " id(s) used by triggers. Save the scene.");
    }
}
