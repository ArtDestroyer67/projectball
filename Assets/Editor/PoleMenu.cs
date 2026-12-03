#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class PoleMenu
{
    [MenuItem("GameObject/Slash Ball/Red Pole (Dash)", false, 10)]
    static void CreateRedPole(MenuCommand command)
    {
        CreatePole(PoleType.Red_Dash, "Red Pole", command);
    }

    [MenuItem("GameObject/Slash Ball/Green Pole (Impulse)", false, 11)]
    static void CreateGreenPole(MenuCommand command)
    {
        CreatePole(PoleType.Green_Impulse, "Green Pole", command);
    }

    static void CreatePole(PoleType type, string poleName, MenuCommand command)
    {
        GameObject pole = new GameObject(poleName);
        GameObjectUtility.SetParentAndAlign(pole, command.context as GameObject);
        Undo.RegisterCreatedObjectUndo(pole, "Create " + poleName);

        pole.AddComponent<SpriteRenderer>();
        pole.AddComponent<GrapplePole>().type = type;

        SceneView sceneView = SceneView.lastActiveSceneView;
        if (sceneView != null)
        {
            Vector3 position = sceneView.pivot;
            position.z = 0f;
            pole.transform.position = position;
        }

        Selection.activeGameObject = pole;
    }
}
#endif
