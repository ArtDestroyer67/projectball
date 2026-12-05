using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class ScrollingBackgroundController : MonoBehaviour
{
    [SerializeField] Vector2 speed = new Vector2(0.1f, 0.05f);
    [SerializeField] float rotation = 0f;
    [SerializeField] float wobble = 0f;

    Material _mat;

    void Awake()
    {
        var img = GetComponent<RawImage>();
        _mat = new Material(img.material);
        img.material = _mat;
        Apply();
    }

    public void Apply()
    {
        _mat.SetVector("_Speed", speed);
        _mat.SetFloat("_Rotation", rotation);
        _mat.SetFloat("_WobbleAmount", wobble);
    }

    void OnValidate()
    {
        if (_mat != null) Apply();
    }

    void OnDestroy()
    {
        if (_mat != null) Destroy(_mat);
    }
}
