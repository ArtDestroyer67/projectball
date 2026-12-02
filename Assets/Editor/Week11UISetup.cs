#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// เมนู: Tools > Week11 > Build UI in Current Scene
// สร้าง Canvas + HP(หัวใจ) + Score + Pause/Resume/Restart + Win/Lose ให้ scene ที่เปิดอยู่
public static class Week11UISetup
{
    const string CanvasName = "UI Canvas (Week11)";

    [MenuItem("Tools/Week11/Build UI in Current Scene")]
    public static void Build()
    {
        // 1) Gamemanager + Player
        var gm = Object.FindFirstObjectByType<Gamemanager>();
        if (gm == null)
        {
            gm = new GameObject("Gamemanager").AddComponent<Gamemanager>();
            Undo.RegisterCreatedObjectUndo(gm.gameObject, "Create Gamemanager");
        }
        if (gm.Hp <= 0) gm.Hp = 3; // Level01 เดิมตั้ง Hp = 0 ไว้
        var player = Object.FindFirstObjectByType<Player>();
        if (gm.player == null && player != null) gm.player = player;
        if (player == null) Debug.LogWarning("[Week11] ไม่พบ Player (prefab Player) ใน scene นี้");
        EditorUtility.SetDirty(gm);

        // 1.5) AudioManager (เสียงเหรียญ / damage / กุญแจ) -- ช่อง Clip ว่าง = ใช้เสียงอัตโนมัติ
        if (Object.FindFirstObjectByType<AudioManager>() == null)
        {
            var am = new GameObject("AudioManager").AddComponent<AudioManager>();
            Undo.RegisterCreatedObjectUndo(am.gameObject, "Create AudioManager");
        }

        // 2) ลบ UI เก่าถ้าเคยสร้าง
        var old = GameObject.Find(CanvasName);
        if (old != null) Object.DestroyImmediate(old);

        // 3) Canvas
        var canvasGO = new GameObject(CanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(canvasGO, "Create UI");
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var ui = canvasGO.AddComponent<UIManager>();
        var root = canvasGO.transform;

        // 4) HUD
        // HP = หัวใจ (sprite)  -- ถ้ามีรูปของตัวเองให้วางทับ Assets/Sprite/Heart_Full.png / Heart_Empty.png
        ui.heartFull = GetOrCreateHeart("Assets/Sprite/Heart_Full.png", new Color(0.92f, 0.15f, 0.2f, 1f));
        ui.heartEmpty = GetOrCreateHeart("Assets/Sprite/Heart_Empty.png", new Color(0.2f, 0.2f, 0.2f, 0.55f));
        var heartRt = NewRect("Hearts", root);
        heartRt.anchorMin = heartRt.anchorMax = heartRt.pivot = new Vector2(0, 1);
        heartRt.anchoredPosition = new Vector2(30, -30);
        heartRt.sizeDelta = new Vector2(700, 100);
        var layout = heartRt.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 10;
        layout.childAlignment = TextAnchor.UpperLeft;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        ui.heartContainer = heartRt;

        ui.scoreText = MakeText(root, "Score Text", "Score : 0", 56, TextAnchor.UpperLeft,
            new Vector2(0, 1), new Vector2(30, -140), new Vector2(600, 80));

        ui.pauseButton = MakeButton(root, "Pause Button", "Pause", new Vector2(1, 1),
            new Vector2(-30, -30), new Vector2(220, 90), new Color(0.2f, 0.2f, 0.2f, 0.9f));

        // 5) Pause panel (Resume + Restart)
        ui.pausePanel = MakePanel(root, "Pause Panel");
        MakeText(ui.pausePanel.transform, "Title", "PAUSED", 120, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 220), new Vector2(900, 160));
        var resume = MakeButton(ui.pausePanel.transform, "Resume Button", "Resume", new Vector2(0.5f, 0.5f),
            new Vector2(0, 40), new Vector2(420, 120), new Color(0.2f, 0.65f, 0.3f, 1f));
        var restartP = MakeButton(ui.pausePanel.transform, "Restart Button", "Restart", new Vector2(0.5f, 0.5f),
            new Vector2(0, -120), new Vector2(420, 120), new Color(0.85f, 0.5f, 0.1f, 1f));

        // 6) Win / Lose panel
        ui.endPanel = MakePanel(root, "End Panel");
        ui.resultText = MakeText(ui.endPanel.transform, "Result Text", "YOU WIN!", 160, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1200, 220));
        var restartE = MakeButton(ui.endPanel.transform, "Restart Button", "Restart", new Vector2(0.5f, 0.5f),
            new Vector2(0, -60), new Vector2(420, 120), new Color(0.85f, 0.5f, 0.1f, 1f));

        ui.pausePanel.SetActive(false);
        ui.endPanel.SetActive(false);

        // 7) ผูกปุ่ม -> UIManager
        UnityEventTools.AddPersistentListener(ui.pauseButton.onClick, ui.OnPauseClicked);
        UnityEventTools.AddPersistentListener(resume.onClick, ui.OnResumeClicked);
        UnityEventTools.AddPersistentListener(restartP.onClick, ui.OnRestartClicked);
        UnityEventTools.AddPersistentListener(restartE.onClick, ui.OnRestartClicked);

        // 8) EventSystem (ต้องมี ไม่งั้นปุ่มกดไม่ได้)
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
            Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
        }

        // 9) Restart ใช้ SceneManager.LoadScene -> scene ต้องอยู่ใน Build Settings
        var scene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(scene.path))
        {
            var list = EditorBuildSettings.scenes.ToList();
            if (!list.Any(s => s.path == scene.path))
            {
                list.Add(new EditorBuildSettingsScene(scene.path, true));
                EditorBuildSettings.scenes = list.ToArray();
                Debug.Log("[Week11] เพิ่ม " + scene.path + " เข้า Build Settings แล้ว");
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = canvasGO;
        Debug.Log("[Week11] สร้าง UI เสร็จ -> กด Ctrl+S เพื่อ Save scene แล้วกด Play");
    }

    // ---------- สร้าง/โหลด sprite หัวใจ ----------
    static Sprite GetOrCreateHeart(string path, Color color)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing; // มีอยู่แล้ว (เช่นใส่รูปของตัวเอง) -> ใช้ตัวนั้น

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tex = DrawHeart(128, color);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Texture2D DrawHeart(int size, Color c)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color[size * size];
        const int ss = 3; // supersample ให้ขอบเนียน
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hit = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float u = ((x + (sx + 0.5f) / ss) / size * 2f - 1f) * 1.3f;
                    float v = ((y + (sy + 0.5f) / ss) / size * 2f - 1f) * 1.3f + 0.12f;
                    float a = u * u + v * v - 1f;
                    if (a * a * a - u * u * v * v * v <= 0f) hit++;
                }
                px[y * size + x] = new Color(c.r, c.g, c.b, c.a * hit / (ss * ss));
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    // ---------- helpers ----------
    static Font GetFont() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static Text MakeText(Transform parent, string name, string content, int size, TextAnchor align,
        Vector2 anchor, Vector2 pos, Vector2 sizeDelta)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        var t = rt.gameObject.AddComponent<Text>();
        t.font = GetFont();
        t.text = content;
        t.fontSize = size;
        t.fontStyle = FontStyle.Bold;
        t.alignment = align;
        t.color = Color.white;
        t.raycastTarget = false;
        var shadow = rt.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0, 0, 0, 0.7f);
        return t;
    }

    static Button MakeButton(Transform parent, string name, string label, Vector2 anchor,
        Vector2 pos, Vector2 sizeDelta, Color color)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = sizeDelta;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;

        var textRt = NewRect("Label", rt);
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = textRt.offsetMax = Vector2.zero;
        var t = textRt.gameObject.AddComponent<Text>();
        t.font = GetFont();
        t.text = label;
        t.fontSize = Mathf.RoundToInt(sizeDelta.y * 0.4f);
        t.fontStyle = FontStyle.Bold;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        t.raycastTarget = false;
        return btn;
    }

    static GameObject MakePanel(Transform parent, string name)
    {
        var rt = NewRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = new Color(0, 0, 0, 0.75f);
        return rt.gameObject;
    }
}
#endif
