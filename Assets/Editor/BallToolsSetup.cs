#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor shortcuts (menu: Tools > Ball):
//   Tutorial > Create Sensor Door        door that moves when the player is near
//   Tutorial > Create Box Dialogue Hitbox   old dialogue box (locks the player, press to continue)
//   Tutorial > Create Text Popup Hitbox (Show / Hide)   pure-text hint that stays until a Hide hitbox is touched
//   Create Intro Cutscene Scene          scene "Intro" (MainMenu Play loads it)
//   Boss > Create Boss Test Scene        ready-to-play arena "BossTest"
//   Boss > Add Boss To Current Scene     boss + two hands + middle trigger in the open scene
public static class BallToolsSetup
{
    const string GenFolder = "Assets/Sprite/Generated";
    const string IntroScenePath = "Assets/Scenes/Intro.unity";
    const string BossScenePath = "Assets/Scenes/BossTest.unity";

    // ================================================================ Tutorial tools
    [MenuItem("Tools/Ball/Tutorial/Create Sensor Door")]
    public static void CreateSensorDoor()
    {
        var go = new GameObject("Sensor Door");
        Undo.RegisterCreatedObjectUndo(go, "Create Sensor Door");
        go.transform.position = SpawnPoint();
        go.transform.localScale = new Vector3(1f, 3f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSquare();
        sr.color = new Color(0.55f, 0.35f, 0.2f);
        go.AddComponent<BoxCollider2D>();
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        var sensor = go.AddComponent<SensorMover>();
        sensor.radius = 3f;
        sensor.offsetToPoint2 = new Vector2(0f, 3.2f);

        Selection.activeGameObject = go;
        Debug.Log("[Ball] Sensor Door created. Yellow circle = sensor radius, cyan line = position 1 -> 2 (select it to see).");
    }

    [MenuItem("Tools/Ball/Tutorial/Create Box Dialogue Hitbox (old, locks player)")]
    public static void CreateDialogueHitbox()
    {
        var go = new GameObject("Dialogue Hitbox");
        Undo.RegisterCreatedObjectUndo(go, "Create Dialogue Hitbox");
        go.transform.position = SpawnPoint();

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(3f, 3f);
        box.isTrigger = true;

        var trigger = go.AddComponent<TriggerEvent2D>();
        trigger.triggerOnce = true;

        var dialogue = go.AddComponent<DialogueTrigger>();
        dialogue.lines = new[]
        {
            new DialogueLine { speaker = "Guide", text = "Welcome! Use A / D to move and SPACE to jump." },
            new DialogueLine { speaker = "Guide", text = "Press CTRL in the air to slam the ground!" },
        };

        // the hitbox's On Enter event -> DialogueTrigger.Play  (change / add more in the Inspector)
        UnityEventTools.AddPersistentListener(trigger.onEnter, dialogue.Play);

        Selection.activeGameObject = go;
        Debug.Log("[Ball] Dialogue Hitbox created. Edit the lines in DialogueTrigger. Other events can be added to On Enter / On Exit.");
    }

    // Text popup: pure text, no pause, stays until a "Hide" hitbox is touched
    [MenuItem("Tools/Ball/Tutorial/Create Text Popup Hitbox (Show)")]
    public static void CreateTextPopupShow()
    {
        var go = new GameObject("Text Popup (Show)");
        Undo.RegisterCreatedObjectUndo(go, "Create Text Popup Hitbox");
        go.transform.position = SpawnPoint();

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(3f, 3f);
        box.isTrigger = true;

        var popup = go.AddComponent<TextPopupTrigger>();
        popup.mode = TextPopupTrigger.Mode.Show;
        // default tutorial text comes from TextPopupTrigger (typewriter + fade)

        Selection.activeGameObject = go;
        Debug.Log("[Ball] Text Popup (Show) created. Edit the message in TextPopupTrigger. Place a Text Popup (Hide) hitbox ahead to remove it.");
    }

    [MenuItem("Tools/Ball/Tutorial/Create Text Popup Hitbox (Hide)")]
    public static void CreateTextPopupHide()
    {
        var go = new GameObject("Text Popup (Hide)");
        Undo.RegisterCreatedObjectUndo(go, "Create Text Hide Hitbox");
        go.transform.position = SpawnPoint();

        var box = go.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1f, 6f);
        box.isTrigger = true;

        var popup = go.AddComponent<TextPopupTrigger>();
        popup.mode = TextPopupTrigger.Mode.Hide;   // empty Popup Id = hides every text

        Selection.activeGameObject = go;
        Debug.Log("[Ball] Text Popup (Hide) created. Empty Popup Id hides all texts; type an id to hide only that one.");
    }

    // ================================================================ Intro scene
    [MenuItem("Tools/Ball/Create Intro Cutscene Scene")]
    public static void CreateIntroScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RemoveDefaultLight();
        var cam = Camera.main;
        if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }

        var cut = new GameObject("Intro Cutscene").AddComponent<IntroCutscene>();
        cut.slides = IntroCutscene.DefaultSlides();
        cut.nextSceneName = "Level01";
        cut.BuildCanvasInScene();   // canvas is real scene objects, not spawned in code

        EditorSceneManager.SaveScene(scene, IntroScenePath);
        AddToBuildSettings(IntroScenePath);
        Debug.Log("[Ball] Intro scene saved. MainMenu > Play now shows it first. Edit the slides on 'Intro Cutscene'.");
    }

    [MenuItem("Tools/Ball/Build Intro Canvas In Open Scene")]
    public static void BuildIntroCanvasInOpenScene()
    {
        var cut = Object.FindFirstObjectByType<IntroCutscene>();
        if (cut == null) { Debug.LogWarning("[Ball] No IntroCutscene in the open scene. Open Assets/Scenes/Intro.unity first."); return; }
        cut.BuildCanvasInScene();
        EditorSceneManager.MarkSceneDirty(cut.gameObject.scene);
        Selection.activeGameObject = cut.gameObject;
    }

    // ================================================================ Boss
    [MenuItem("Tools/Ball/Boss/Create Boss Test Scene")]
    public static void CreateBossTestScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        RemoveDefaultLight();

        var cam = Camera.main;
        if (cam != null)
        {
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.05f, 0.1f);
        }

        // arena: floor top is at y = -4
        MakeBlock("Floor", new Vector2(0f, -5f), new Vector2(26f, 2f), new Color(0.25f, 0.22f, 0.3f));
        MakeBlock("Wall Left", new Vector2(-13f, 0f), new Vector2(2f, 16f), new Color(0.2f, 0.18f, 0.25f));
        MakeBlock("Wall Right", new Vector2(13f, 0f), new Vector2(2f, 16f), new Color(0.2f, 0.18f, 0.25f));

        // player + two grapple poles (optional dash targets)
        var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Player.prefab");
        if (playerPrefab != null)
        {
            var p = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            p.transform.position = new Vector3(-9f, -3.4f, 0f);
        }
        else Debug.LogWarning("[Ball] Assets/Prefab/Player.prefab not found - add your Player to the scene.");

        var pole = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/GreenGrapple.prefab");
        if (pole != null)
        {
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                var g = (GameObject)PrefabUtility.InstantiatePrefab(pole);
                g.transform.position = new Vector3(x, -0.5f, 0f);
            }
        }

        // Gamemanager + hearts + score + pause/win panels (Tools > Ball > Build UI in Current Scene)
        BallUISetup.Build();
        var gm = Object.FindFirstObjectByType<Gamemanager>();
        if (gm != null)
        {
            gm.Hp = 5;
            var blood = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/BloodVFX.prefab");
            gm.VFX = new[] { blood };
            EditorUtility.SetDirty(gm);
        }

        BuildBoss(Vector2.zero, -4f);

        EditorSceneManager.SaveScene(scene, BossScenePath);
        AddToBuildSettings(BossScenePath);
        Debug.Log("[Ball] BossTest scene saved. Press Play, walk to the middle of the room to start the encounter.");
    }

    [MenuItem("Tools/Ball/Boss/Add Boss To Current Scene")]
    public static void AddBossToScene()
    {
        // room center = scene view center, floor = a bit below it
        Vector3 c = SpawnPoint();
        var boss = BuildBoss(new Vector2(c.x, c.y), c.y - 3f);
        Selection.activeGameObject = boss.gameObject;
        Debug.Log("[Ball] Boss added. Move 'Left Hand' / 'Right Hand' so they sit just above your floor (low position). "
                + "Needs a Gamemanager with VFX[0] = blood prefab.");
    }

    // Builds: Boss (BossController) > Body, Left Hand, Right Hand + an Encounter Trigger in the middle
    static BossController BuildBoss(Vector2 center, float floorY)
    {
        var faceSprite = GetFace();
        var handSprite = GetHand();

        var root = new GameObject("Boss");
        Undo.RegisterCreatedObjectUndo(root, "Create Boss");
        root.transform.position = new Vector3(center.x, center.y, 0f);
        var boss = root.AddComponent<BossController>();
        boss.portrait = faceSprite;

        // body (just visual)
        var body = new GameObject("Body");
        body.transform.SetParent(root.transform, false);
        body.transform.position = new Vector3(center.x, floorY + 8f, 0f);
        var bodySr = body.AddComponent<SpriteRenderer>();
        bodySr.sprite = faceSprite;
        bodySr.sortingOrder = -5;
        boss.body = body.transform;

        // hands: low position = the vulnerable one (top of the hand is within jump reach)
        boss.leftHand = MakeHand("Left Hand", root.transform, new Vector2(center.x - 6f, floorY + 0.8f), handSprite, false);
        boss.rightHand = MakeHand("Right Hand", root.transform, new Vector2(center.x + 6f, floorY + 0.8f), handSprite, true);

        // hitbox in the middle of the room: when the player gets there, the encounter starts
        var tg = new GameObject("Encounter Trigger");
        tg.transform.SetParent(root.transform, false);
        tg.transform.position = new Vector3(center.x, floorY + 2f, 0f);
        var box = tg.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1.5f, 6f);
        box.isTrigger = true;
        var trigger = tg.AddComponent<TriggerEvent2D>();
        trigger.triggerOnce = true;
        UnityEventTools.AddPersistentListener(trigger.onEnter, boss.BeginEncounter);

        EditorUtility.SetDirty(boss);
        return boss;
    }

    static BossHand MakeHand(string name, Transform parent, Vector2 pos, Sprite sprite, bool flip)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.flipX = flip;
        sr.sortingOrder = 5;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1.8f, 1.3f);

        var hand = go.AddComponent<BossHand>();   // adds the kinematic Rigidbody2D itself
        hand.spriteRenderer = sr;
        hand.muzzleOffset = new Vector2(flip ? -0.6f : 0.6f, -0.2f);
        return hand;
    }

    // ================================================================ helpers
    static Vector3 SpawnPoint()
    {
        var sv = SceneView.lastActiveSceneView;
        if (sv == null) return Vector3.zero;
        var p = sv.pivot;
        p.z = 0f;
        return p;
    }

    static void RemoveDefaultLight()
    {
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            Object.DestroyImmediate(l.gameObject);
    }

    static void MakeBlock(string name, Vector2 pos, Vector2 size, Color color)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSquare();
        sr.color = color;
        go.AddComponent<BoxCollider2D>();
    }

    static void AddToBuildSettings(string path)
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (list.Any(s => s.path == path)) return;
        list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // ---------------------------------------------------------------- placeholder sprites (replace with your art)
    static Sprite GetSquare()
    {
        return GetOrCreate("Square", 4f, () =>
        {
            var t = new Texture2D(4, 4);
            var px = new Color[16];
            for (int i = 0; i < px.Length; i++) px[i] = Color.white;
            t.SetPixels(px);
            return t;
        }, FilterMode.Point);
    }

    static Sprite GetHand()
    {
        return GetOrCreate("BossHand", 64f, () =>
        {
            const int w = 128, h = 96;
            var mask = new bool[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool palm = x >= 8 && x < 120 && y >= 6 && y < 62;
                    bool finger = false;
                    for (int i = 0; i < 4; i++)
                    {
                        int fx = 12 + i * 28;
                        if (x >= fx && x < fx + 22 && y >= 56 && y < 90 - (i == 0 || i == 3 ? 8 : 0)) finger = true;
                    }
                    mask[y * w + x] = palm || finger;
                }
            return Paint(w, h, mask, new Color(0.9f, 0.68f, 0.52f), new Color(0.3f, 0.12f, 0.1f));
        }, FilterMode.Point);
    }

    static Sprite GetFace()
    {
        return GetOrCreate("BossFace", 64f, () =>
        {
            const int s = 256;
            var mask = new bool[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    mask[y * s + x] = (new Vector2(x, y) - new Vector2(128, 128)).sqrMagnitude < 120 * 120;
            var tex = Paint(s, s, mask, new Color(0.5f, 0.2f, 0.6f), new Color(0.15f, 0.05f, 0.2f));

            // eyes, angry brows, teeth
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    if (!mask[y * s + x]) continue;
                    Vector2 p = new Vector2(x, y);
                    bool eyeL = (p - new Vector2(90, 150)).sqrMagnitude < 26 * 26;
                    bool eyeR = (p - new Vector2(166, 150)).sqrMagnitude < 26 * 26;
                    bool pupilL = (p - new Vector2(98, 146)).sqrMagnitude < 10 * 10;
                    bool pupilR = (p - new Vector2(158, 146)).sqrMagnitude < 10 * 10;
                    bool browL = x > 55 && x < 120 && Mathf.Abs(y - (188 - (x - 55) * 0.35f)) < 5;
                    bool browR = x > 136 && x < 201 && Mathf.Abs(y - (165 + (x - 136) * 0.35f)) < 5;
                    bool mouth = x > 70 && x < 186 && y > 55 && y < 95;
                    bool teeth = mouth && y > 78 && (x / 12) % 2 == 0;

                    if (pupilL || pupilR || browL || browR) tex.SetPixel(x, y, Color.black);
                    else if (eyeL || eyeR) tex.SetPixel(x, y, Color.white);
                    else if (teeth) tex.SetPixel(x, y, Color.white);
                    else if (mouth) tex.SetPixel(x, y, new Color(0.1f, 0f, 0f));
                }
            tex.Apply();
            return tex;
        }, FilterMode.Bilinear);
    }

    // fills the mask with a color and draws a dark outline on its edge
    static Texture2D Paint(int w, int h, bool[] mask, Color fill, Color line)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!mask[y * w + x]) { px[y * w + x] = Color.clear; continue; }
                bool edge = false;
                for (int dy = -2; dy <= 2 && !edge; dy++)
                    for (int dx = -2; dx <= 2 && !edge; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || !mask[ny * w + nx]) edge = true;
                    }
                px[y * w + x] = edge ? line : fill;
            }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    static Sprite GetOrCreate(string fileName, float ppu, System.Func<Texture2D> make, FilterMode filter)
    {
        if (!AssetDatabase.IsValidFolder(GenFolder)) AssetDatabase.CreateFolder("Assets/Sprite", "Generated");
        string path = GenFolder + "/" + fileName + ".png";

        if (!File.Exists(path))
        {
            var tex = make();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filter;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
#endif
