using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class SoundTesterSetup
{
    private const string ScenePath = "Assets/Scenes/SoundTest.unity";

    [MenuItem("Tools/Sound Tester/Create Sound Test Scene")]
    public static void Create()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Sound Test scene",
                ScenePath + " already exists.\nRebuild it? (anything you changed in it is lost)", "Rebuild", "Cancel"))
            return;

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGO = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGO.tag = "MainCamera";
        var cam = camGO.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.07f, 0.07f, 0.09f);
        cam.orthographic = true;

        var canvasGO = new GameObject("SoundTest Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var root = canvasGO.transform;

        var title = UIBuilder.MakeText(root, "Title", "SOUND TESTER", 30, TextAnchor.UpperLeft,
            new Vector2(0f, 1f), new Vector2(60f, -30f), new Vector2(800f, 50f));
        title.color = new Color(0.6f, 0.6f, 0.65f);

        var nowPlaying = UIBuilder.MakeText(root, "Now Playing", "", 84, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(1500f, 110f));

        var info = UIBuilder.MakeText(root, "Info", "", 30, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(1800f, 50f));
        info.color = new Color(0.75f, 0.75f, 0.8f);

        var hint = UIBuilder.MakeText(root, "Hint", "Click a sound    |    Arrow keys = previous / next    |    Enter or Space = replay",
            26, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0f, -255f), new Vector2(1800f, 40f));
        hint.color = new Color(0.5f, 0.5f, 0.55f);

        var dark = new Color(0.22f, 0.22f, 0.28f);
        var stop = UIBuilder.MakeButton(root, "Stop Button", "Stop", new Vector2(1f, 1f),
            new Vector2(-60f, -30f), new Vector2(260f, 80f), dark);
        var playAll = UIBuilder.MakeButton(root, "Play All Button", "Play All", new Vector2(1f, 1f),
            new Vector2(-340f, -30f), new Vector2(260f, 80f), dark);
        var playAllLabel = playAll.transform.Find("Label").GetComponent<Text>();

        var svRT = UIBuilder.NewRect("Scroll View", root);
        svRT.anchorMin = Vector2.zero;
        svRT.anchorMax = Vector2.one;
        svRT.offsetMin = new Vector2(60f, 40f);
        svRT.offsetMax = new Vector2(-60f, -310f);
        UIBuilder.AddBackground(svRT, new Color(0f, 0f, 0f, 0.35f));
        var scroll = svRT.gameObject.AddComponent<ScrollRect>();

        var viewport = UIBuilder.NewRect("Viewport", svRT);
        UIBuilder.Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        var content = UIBuilder.NewRect("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = Vector2.zero;
        var vlg = content.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.padding = new RectOffset(12, 12, 12, 12);
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 45f;

        var testerGO = new GameObject("SoundTester");
        var tester = testerGO.AddComponent<SoundTester>();
        tester.scroll = scroll;
        tester.listRoot = content;
        tester.nowPlayingText = nowPlaying;
        tester.infoText = info;
        tester.stopButton = stop;
        tester.playAllButton = playAll;
        tester.playAllLabel = playAllLabel;

        // Drop your recorded clips on this AudioManager (same slots as the game's one) to hear them in the list.
        var am = new GameObject("AudioManager").AddComponent<AudioManager>();
        am.playBgmOnStart = false;

        UIBuilder.EnsureEventSystem();

        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("[SoundTester] Created " + ScenePath + ". Press Play to hear every sound.");
        EditorUtility.DisplayDialog("Sound Test scene created",
            ScenePath + "\n\nPress Play to test every sound.\n\nTo hear your own recordings here, drag them into the slots of the AudioManager object in this scene.",
            "OK");
    }
}
