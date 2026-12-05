using UnityEngine;

[DefaultExecutionOrder(10000)]
public class CameraShake : MonoBehaviour
{
    private float duration;
    private float magnitude;
    private float timeLeft;
    private Vector3 lastOffset;

    public static void Shake(float duration = 0.12f, float magnitude = 0.06f)
    {
        var cam = Camera.main;
        if (cam == null) return;

        if (cam.orthographic) magnitude *= cam.orthographicSize / 5f;

        var s = cam.GetComponent<CameraShake>();
        if (s == null) s = cam.gameObject.AddComponent<CameraShake>();
        s.duration = Mathf.Max(0.01f, duration);
        s.magnitude = magnitude;
        s.timeLeft = s.duration;
    }

    private void Update()
    {

        if (lastOffset != Vector3.zero)
        {
            transform.position -= lastOffset;
            lastOffset = Vector3.zero;
        }
    }

    private void LateUpdate()
    {
        if (timeLeft <= 0f) return;

        timeLeft -= Time.unscaledDeltaTime;
        float fade = Mathf.Clamp01(timeLeft / duration);
        Vector2 r = Random.insideUnitCircle * magnitude * fade;
        lastOffset = new Vector3(r.x, r.y, 0f);
        transform.position += lastOffset;
    }
}
