#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Right-click in Hierarchy  >  Slash Ball  >  Red Pole / Green Pole
// (or the GameObject menu). Drops the pole in the middle of the Scene view.
public static class PoleMenu
{
    [MenuItem("GameObject/Slash Ball/Red Pole (Dash)", false, 10)]
    static void Red(MenuCommand c) { Create(PoleType.Red_Dash, "Red Pole", c); }

    [MenuItem("GameObject/Slash Ball/Green Pole (Impulse)", false, 11)]
    static void Green(MenuCommand c) { Create(PoleType.Green_Impulse, "Green Pole", c); }

    static void Create(PoleType type, string name, MenuCommand cmd)
    {
        var go = new GameObject(name);
        GameObjectUtility.SetParentAndAlign(go, cmd.context as GameObject);
        Undo.RegisterCreatedObjectUndo(go, "Create " + name);

        var pole = go.AddComponent<GrapplePole>();
        pole.type = type;

        var sv = SceneView.lastActiveSceneView;
        if (sv != null)
        {
            Vector3 p = sv.pivot;
            p.z = 0f;
            go.transform.position = p;
        }
        Selection.activeGameObject = go;
    }
}
#endif
