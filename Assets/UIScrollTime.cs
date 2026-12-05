using UnityEngine;

[DisallowMultipleComponent]
public class UIScrollTime : MonoBehaviour
{
    static readonly int UnscaledTimeID = Shader.PropertyToID("_UIUnscaledTime");

    void Update()
    {
        Shader.SetGlobalFloat(UnscaledTimeID, Time.unscaledTime);
    }
}
