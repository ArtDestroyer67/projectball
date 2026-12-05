#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Tools > Ball > Choose Main Menu Scene
// Pick the scene you designed yourself: it becomes scene 0 in Build Settings,
// so it is the first thing the game shows (and where "Menu" / "Back" buttons return).
// Put a MainMenu component in that scene and hook your buttons to it.
public class ChooseMenuSceneWindow : EditorWindow
{
    SceneAsset scene;

    [MenuItem("Tools/Ball/Choose Main Menu Scene")]
    static void Open()
    {
        var w = GetWindow<ChooseMenuSceneWindow>(true, "Main Menu Scene");
        w.minSize = new Vector2(380, 90);
        var first = EditorBuildSettings.scenes.Length > 0 ? EditorBuildSettings.scenes[0].path : null;
        if (!string.IsNullOrEmpty(first)) w.scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(first);
    }

    void OnGUI()
    {
        EditorGUILayout.Space();
        scene = (SceneAsset)EditorGUILayout.ObjectField("Main menu scene", scene, typeof(SceneAsset), false);
        EditorGUILayout.Space();
        using (new EditorGUI.DisabledScope(scene == null))
        {
            if (GUILayout.Button("Use this scene as the main menu", GUILayout.Height(30)))
                BallMenuSetup.PutFirstInBuildSettings(AssetDatabase.GetAssetPath(scene));
        }
    }
}
#endif
