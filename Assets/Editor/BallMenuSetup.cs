#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Editor shortcuts:
//   Tools > Ball > Create Main Menu UI in Current Scene   (spawns the default, editable menu UI)
//   Tools > Ball > Open / Create Main Menu Scene           (and puts it first in Build Settings)
//   Tools > Ball > Create Gem                              (spawns a gem; also GameObject > Ball > Gem)
public static class BallMenuSetup
{
    const string BgPath = "Assets/Sprite/MenuBG_Seamless.png";
    const string GemPngPath = "Assets/Sprite/Gem.png";
    const string GemPrefabPath = "Assets/Prefab/Gem.prefab";
    const string MenuScenePath = "Assets/Scenes/MainMenu.unity";

    // ---------------------------------------------------------------- Main menu
    [MenuItem("Tools/Ball/Create Main Menu UI in Current Scene")]
    public static void CreateMenuInCurrentScene()
    {
        var existingMenu = Object.FindFirstObjectByType<MainMenu>();
        if (existingMenu != null && existingMenu.transform.Find("Main Menu Canvas") != null &&
            !EditorUtility.DisplayDialog("Main menu already here",
                "This scene already has a Main Menu Canvas.\nCreating it again DELETES it (and every change you made to it).\n\nCreate it again?",
                "Delete and recreate", "Cancel"))
            return;

        var menu = BuildMenu();
        MakeCurrentSceneTheMenu();
        Selection.activeGameObject = menu.gameObject;
        Debug.Log("[Ball] Main menu UI created. Press Ctrl+S to save the scene.");
    }

    [MenuItem("Tools/Ball/Open or Create Main Menu Scene")]
    public static void OpenOrCreateMenuScene()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(MenuScenePath))
        {
            EditorSceneManager.OpenScene(MenuScenePath);
        }
        else
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildMenu();
            EditorSceneManager.SaveScene(scene, MenuScenePath);
        }
        PutFirstInBuildSettings(MenuScenePath);
    }

    [MenuItem("Tools/Ball/Create Settings Panel in Current Scene")]
    public static void CreateSettingsPanelInCurrentScene()
    {
        var menu = Object.FindFirstObjectByType<MainMenu>();
        if (menu == null || menu.playButton == null)
        {
            EditorUtility.DisplayDialog("No main menu", "Create the menu first: Tools > Ball > Create Main Menu UI in Current Scene.", "OK");
            return;
        }
        var existing = menu.settingsPanel != null ? menu.settingsPanel : menu.GetComponentInChildren<SettingsPanel>(true);
        if (existing != null && !EditorUtility.DisplayDialog("Settings panel already here",
                "The menu already has a Settings Panel.\nCreating it again DELETES it (and every change you made to it).\n\nCreate it again?",
                "Delete and recreate", "Cancel"))
        {
            Selection.activeGameObject = existing.gameObject;
            return;
        }
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);
        AddSettingsPanel(menu);
        Selection.activeGameObject = menu.settingsPanel.gameObject;
        Debug.Log("[Ball] Settings Panel created under the menu canvas (hidden). Tick it on in the Hierarchy to edit it, then Ctrl+S.");
    }

    static void AddSettingsPanel(MainMenu menu)
    {
        var canvas = menu.playButton.GetComponentInParent<Canvas>();
        if (canvas == null) return;
        var panel = SettingsPanel.Create(canvas.rootCanvas.transform);
        Undo.RegisterCreatedObjectUndo(panel.gameObject, "Create Settings Panel");
        menu.settingsPanel = panel;
        EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    // The scene you built the menu in becomes the first scene of the game (scene 0 in Build Settings)
    static void MakeCurrentSceneTheMenu()
    {
        var scene = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(scene.path))
        {
            Debug.Log("[Ball] Save this scene (Ctrl+S) and run Tools > Ball > Create Main Menu UI in Current Scene again to make it the first scene, or add it to Build Settings at index 0 yourself.");
            return;
        }
        PutFirstInBuildSettings(scene.path);
    }

    static MainMenu BuildMenu()
    {
        var menu = Object.FindFirstObjectByType<MainMenu>();
        if (menu == null)
        {
            menu = new GameObject("MainMenu").AddComponent<MainMenu>();
            Undo.RegisterCreatedObjectUndo(menu.gameObject, "Create Main Menu");
        }

        menu.BuildDefaultUI(false);
        UnityEventTools.AddPersistentListener(menu.playButton.onClick, menu.OnPlayClicked);
        UnityEventTools.AddPersistentListener(menu.settingsButton.onClick, menu.OnSettingsClicked);
        UnityEventTools.AddPersistentListener(menu.quitButton.onClick, menu.OnQuitClicked);
        AddSettingsPanel(menu);

        // a camera is needed so the screen is not "No cameras rendering"
        if (Camera.main == null && Object.FindFirstObjectByType<Camera>() == null)
        {
            var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGO.transform.position = new Vector3(0, 0, -10);
            Undo.RegisterCreatedObjectUndo(camGO, "Create Camera");
        }

        // pure white behind everything
        var menuCam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
        if (menuCam != null)
        {
            Undo.RecordObject(menuCam, "White camera");
            menuCam.clearFlags = CameraClearFlags.SolidColor;
            menuCam.backgroundColor = Color.white;
            EditorUtility.SetDirty(menuCam);
        }

        EditorUtility.SetDirty(menu);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return menu;
    }

    static Texture2D GetOrCreateSeamless()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(BgPath);
        if (existing != null) return existing;

        var tex = ProceduralSprites.SeamlessTexture(256);
        Directory.CreateDirectory(Path.GetDirectoryName(BgPath));
        File.WriteAllBytes(BgPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(BgPath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(BgPath);
        importer.textureType = TextureImporterType.Default;
        importer.wrapMode = TextureWrapMode.Repeat;   // required for seamless looping
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(BgPath);
    }

    static void PutFirstInBuildSettings(string path)
    {
        var list = EditorBuildSettings.scenes.Where(s => s.path != path).ToList();
        list.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("[Ball] " + path + " is now scene 0 in Build Settings.");
    }

    // ---------------------------------------------------------------- Gem
    [MenuItem("Tools/Ball/Create Gem")]
    [MenuItem("GameObject/Ball/Gem", false, 10)]
    public static void CreateGem()
    {
        var prefab = GetOrCreateGemPrefab();
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

        var view = SceneView.lastActiveSceneView;
        Vector3 pos = view != null ? view.pivot : Vector3.zero;
        pos.z = 0f;
        go.transform.position = pos;

        Undo.RegisterCreatedObjectUndo(go, "Create Gem");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    static GameObject GetOrCreateGemPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(GemPrefabPath);
        if (existing != null) return existing;

        var sprite = GetOrCreateGemSprite();
        var temp = new GameObject("Gem");
        var sr = temp.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        var gem = temp.AddComponent<Gem>();
        sr.color = gem.gemColor;
        sr.sortingOrder = 5;
        gem.EnsureSetup();   // adds the trigger collider

        Directory.CreateDirectory(Path.GetDirectoryName(GemPrefabPath));
        var prefab = PrefabUtility.SaveAsPrefabAsset(temp, GemPrefabPath);
        Object.DestroyImmediate(temp);
        return prefab;
    }

    static Sprite GetOrCreateGemSprite()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(GemPngPath);
        if (existing != null) return existing;

        var tex = ProceduralSprites.GemTexture(128);
        Directory.CreateDirectory(Path.GetDirectoryName(GemPngPath));
        File.WriteAllBytes(GemPngPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(GemPngPath);

        var importer = (TextureImporter)AssetImporter.GetAtPath(GemPngPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 128f / 0.7f;   // ~0.7 world units wide
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(GemPngPath);
    }
}
#endif
