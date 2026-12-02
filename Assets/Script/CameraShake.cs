using UnityEngine;

// จอสั่นเล็กน้อย : เรียก CameraShake.Shake() จากที่ไหนก็ได้
// สคริปต์นี้จะถูกเพิ่มเข้า Main Camera ให้เองอัตโนมัติ (กล้องต้องมี tag "MainCamera")
// ใช้วิธีเลื่อนตำแหน่งกล้องเป็น offset แล้วคืนค่าในเฟรมถัดไป -> ใช้ร่วมกับสคริปต์กล้องตาม player ได้
// หมายเหตุ: ถ้าใช้ Cinemachine ตำแหน่งกล้องจะถูก Cinemachine เขียนทับ -> ให้ใช้ Impulse ของ Cinemachine แทน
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

        // กล้อง orthographic ปรับความแรงตามขนาดกล้อง (อ้างอิง size = 5)
        if (cam.orthographic) magnitude *= cam.orthographicSize / 5f;

        var s = cam.GetComponent<CameraShake>();
        if (s == null) s = cam.gameObject.AddComponent<CameraShake>();
        s.duration = Mathf.Max(0.01f, duration);
        s.magnitude = magnitude;
        s.timeLeft = s.duration;
    }

    private void Update()
    {
        // เอา offset ของเฟรมก่อนออก
        if (lastOffset != Vector3.zero)
        {
            transform.position -= lastOffset;
            lastOffset = Vector3.zero;
        }
    }

    private void LateUpdate()
    {
        if (timeLeft <= 0f) return;

        timeLeft -= Time.unscaledDeltaTime; // สั่นได้แม้ตอน Pause
        float fade = Mathf.Clamp01(timeLeft / duration); // ค่อย ๆ เบาลง
        Vector2 r = Random.insideUnitCircle * magnitude * fade;
        lastOffset = new Vector3(r.x, r.y, 0f);
        transform.position += lastOffset;
    }
}
