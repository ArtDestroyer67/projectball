using UnityEngine;

public class Bobbing : MonoBehaviour
{
    public float height = 0.12f;
    public float speed = 2f;

    private Vector3 startPos;
    private float phase;

    private void Awake()
    {
        startPos = transform.position;
        phase = Random.value * 6.28f;
    }

    private void Update()
    {
        transform.position = startPos + Vector3.up * (Mathf.Sin(Time.time * speed + phase) * height);
    }
}
