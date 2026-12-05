#if UNITY_EDITOR
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Menu: Tools > Ball > Build UI in Current Scene
// Creates (as normal, editable objects, all TextMeshPro) a Canvas with:
//   hearts, score, gem counter (icon + text), timer, pause button,
//   pause panel (Resume / Restart / Main Menu),
//   end panel (WIN/LOSE, 3 result stars + goal lines, time + best time, Restart / Next Stage / Main Menu)
// + Gamemanager, AudioManager and EventSystem if the scene has none.
public static class BallUISetup
{
    const string CanvasName = "UI Canvas";
    const string OldCanvasName = "UI Canvas (Week11)";   // replaced when found
    const string FontPath = "Assets/ChakraPetch-Regular SDF.asset";
    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
    static readonly Vector2 TopLeft = new Vector2(0f, 1f);

    [MenuItem("Tools/Ball/Build UI in Current Scene")]
    public static void Build()
    {
        // 1) Gamemanager + Player
        var gm = Object.FindFirstObjectByType<Gamemanager>();
        if (gm == null)
        {
            gm = new GameObject("Gamemanager").AddComponent<Gamemanager>();
            Undo.RegisterCreatedObjectUndo(gm.gameObject, "Create Gamemanager");
        }
        if (gm.Hp <= 0) gm.Hp = 3;
        var player = Object.FindFirstObjectByType<Player>();
        if (gm.player == null && player != null) gm.player = player;
        if (player == null) Debug.LogWarning("[Ball] No Player found in this scene (use the Player prefab).");
        EditorUtility.SetDirty(gm);

        // 1.5) AudioManager
        if (Object.FindFirstObjectByType<AudioManager>() == null)
        {
            var am = new GameObject("AudioManager").AddComponent<AudioManager>();
            Undo.RegisterCreatedObjectUndo(am.gameObject, "Create AudioManager");
        }

        // 2) remove the old UI if it was built before
        foreach (var n in new[] { CanvasName, OldCanvasName })
        {
            var old = GameObject.Find(n);
            if (old != null) Object.DestroyImmediate(old);
        }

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
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);   // null = TMP default font
        if (font == null) Debug.LogWarning("[Ball] " + FontPath + " not found, using the TMP default font.");
        ui.font = font;

        Sprite starSprite = GetOrCreateSprite("Assets/Sprite/Star.png", () => ProceduralSprites.StarTexture(128));
        Sprite gemSprite = GetOrCreateSprite("Assets/Sprite/Gem.png", () => ProceduralSprites.GemTexture(128));
        ui.starSprite = starSprite;
        ui.gemPrefix = "";   // the gem icon replaces the word "Gems"

        // 4) HUD
        ui.heartFull = GetOrCreateSprite("Assets/Sprite/Heart_Full.png", () => DrawHeart(128, new Color(0.92f, 0.15f, 0.2f, 1f)));
        ui.heartEmpty = GetOrCreateSprite("Assets/Sprite/Heart_Empty.png", () => DrawHeart(128, new Color(0.2f, 0.2f, 0.2f, 0.55f)));
        var heartRt = UIBuilder.NewRect("Hearts", root);
        heartRt.anchorMin = heartRt.anchorMax = heartRt.pivot = TopLeft;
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

        ui.scoreTMP = UIBuilder.MakeTMP(root, "Score Text", "Score : 0", 56, TextAlignmentOptions.TopLeft,
            TopLeft, new Vector2(30, -135), new Vector2(600, 80), font);

        // gem counter = icon + text
        var gemIcon = UIBuilder.MakeImage(root, "Gem Icon", gemSprite, TopLeft, new Vector2(30, -220), new Vector2(64, 64));
        gemIcon.rectTransform.pivot = TopLeft;
        gemIcon.rectTransform.anchoredPosition = new Vector2(30, -220);
        ui.gemTMP = UIBuilder.MakeTMP(root, "Gem Text", "0 / 0", 56, TextAlignmentOptions.TopLeft,
            TopLeft, new Vector2(110, -215), new Vector2(500, 80), font);

        ui.timerTMP = UIBuilder.MakeTMP(root, "Timer Text", "Time 0:00.0", 56, TextAlignmentOptions.Top,
            new Vector2(0.5f, 1f), new Vector2(0, -30), new Vector2(1000, 80), font);

        ui.pauseButton = UIBuilder.MakeTMPButton(root, "Pause Button", "Pause", new Vector2(1, 1),
            new Vector2(-30, -30), new Vector2(220, 90), new Color(0.2f, 0.2f, 0.2f, 0.9f), font);
        ui.pauseButton.GetComponent<RectTransform>().pivot = new Vector2(1, 1);

        // 5) Pause panel (Resume / Restart / Main Menu)
        ui.pausePanel = MakePanel(root, "Pause Panel");
        UIBuilder.MakeTMP(ui.pausePanel.transform, "Title", "PAUSED", 120, TextAlignmentOptions.Center,
            Center, new Vector2(0, 220), new Vector2(900, 160), font);
        var resume = UIBuilder.MakeTMPButton(ui.pausePanel.transform, "Resume Button", "Resume", Center,
            new Vector2(0, 40), new Vector2(420, 120), new Color(0.2f, 0.65f, 0.3f, 1f), font);
        var restartP = UIBuilder.MakeTMPButton(ui.pausePanel.transform, "Restart Button", "Restart", Center,
            new Vector2(0, -120), new Vector2(420, 120), new Color(0.85f, 0.5f, 0.1f, 1f), font);
        var menuP = UIBuilder.MakeTMPButton(ui.pausePanel.transform, "Menu Button", "Main Menu", Center,
            new Vector2(0, -280), new Vector2(420, 120), new Color(0.35f, 0.35f, 0.42f, 1f), font);

        // 6) End panel: WIN/LOSE + 3 stars + goals + time + buttons
        ui.endPanel = MakePanel(root, "End Panel");
        var p = ui.endPanel.transform;
        ui.resultTMP = UIBuilder.MakeTMP(p, "Result Text", "YOU WIN!", 160, TextAlignmentOptions.Center,
            Center, new Vector2(0, 400), new Vector2(1200, 220), font);

        ui.resultStarImages = new Image[3];
        ui.goalIconImages = new Image[3];
        ui.goalTMP = new TMP_Text[3];
        float[] rowY = { 70f, -10f, -90f };
        for (int i = 0; i < 3; i++)
        {
            ui.resultStarImages[i] = UIBuilder.MakeImage(p, "Result Star " + (i + 1), starSprite, Center,
                new Vector2((i - 1) * 190f, 215f), new Vector2(160, 160));
            ui.resultStarImages[i].color = new Color(0.28f, 0.28f, 0.3f, 0.9f);

            ui.goalIconImages[i] = UIBuilder.MakeImage(p, "Goal Icon " + (i + 1), starSprite, Center,
                new Vector2(-520f, rowY[i]), new Vector2(64, 64));
            ui.goalIconImages[i].color = new Color(0.28f, 0.28f, 0.3f, 0.9f);

            ui.goalTMP[i] = UIBuilder.MakeTMP(p, "Goal Text " + (i + 1), "Star goal " + (i + 1), 46, TextAlignmentOptions.Left,
                Center, new Vector2(40f, rowY[i]), new Vector2(1000, 70), font);
        }
        ui.timeResultTMP = UIBuilder.MakeTMP(p, "Time Result", "Time 0:00.0", 44, TextAlignmentOptions.Center,
            Center, new Vector2(0, -175), new Vector2(1400, 70), font);

        var restartE = UIBuilder.MakeTMPButton(p, "Restart Button", "Restart", Center,
            new Vector2(-250, -340), new Vector2(420, 120), new Color(0.85f, 0.5f, 0.1f, 1f), font);
        var menuE = UIBuilder.MakeTMPButton(p, "Menu Button", "Main Menu", Center,
            new Vector2(250, -340), new Vector2(420, 120), new Color(0.35f, 0.35f, 0.42f, 1f), font);
        // Next Stage: hidden until the player wins and Gamemanager.nextSceneName is set
        var nextE = UIBuilder.MakeTMPButton(p, "Next Button", "Next Stage", Center,
            new Vector2(0, -340), new Vector2(420, 120), new Color(0.2f, 0.65f, 0.3f, 1f), font);
        nextE.gameObject.SetActive(false);
        ui.nextStageButton = nextE;

        ui.pausePanel.SetActive(false);
        ui.endPanel.SetActive(false);

        // 7) buttons -> UIManager
        UnityEventTools.AddPersistentListener(ui.pauseButton.onClick, ui.OnPauseClicked);
        UnityEventTools.AddPersistentListener(resume.onClick, ui.OnResumeClicked);
        UnityEventTools.AddPersistentListener(restartP.onClick, ui.OnRestartClicked);
        UnityEventTools.AddPersistentListener(menuP.onClick, ui.OnMenuClicked);
        UnityEventTools.AddPersistentListener(restartE.onClick, ui.OnRestartClicked);
        UnityEventTools.AddPersistentListener(menuE.onClick, ui.OnMenuClicked);
        UnityEventTools.AddPersistentListener(nextE.onClick, ui.OnNextStageClicked);
        EditorUtility.SetDirty(ui);

        // 8) EventSystem (buttons need it)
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

        // 9) Restart uses SceneManager.LoadScene -> the scene must be in Build Settings
        var scene = SceneManager.GetActiveScene();
        if (!string.IsNullOrEmpty(scene.path))
        {
            var list = EditorBuildSettings.scenes.ToList();
            if (!list.Any(s => s.path == scene.path))
            {
                list.Add(new EditorBuildSettingsScene(scene.path, true));
                EditorBuildSettings.scenes = list.ToArray();
                Debug.Log("[Ball] Added " + scene.path + " to Build Settings");
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Selection.activeGameObject = canvasGO;
        Debug.Log("[Ball] UI created (TextMeshPro). Press Ctrl+S to save the scene, then Play.");
    }

    // ---------- create / load a sprite asset (an existing file, e.g. your own art, is kept) ----------
    static Sprite GetOrCreateSprite(string path, System.Func<Texture2D> draw)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing != null) return existing;

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var tex = draw();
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

    static GameObject MakePanel(Transform parent, string name)
    {
        var rt = UIBuilder.NewRect(name, parent);
        UIBuilder.Stretch(rt);
        UIBuilder.AddBackground(rt, new Color(0, 0, 0, 0.75f));
        return rt.gameObject;
    }
}
#endif
