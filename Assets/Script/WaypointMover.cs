using UnityEngine;

public class WaypointMover : MonoBehaviour
{
    public Transform[] points;
    public float speed = 2f;
    public float waitTime = 0f;
    public bool pingPong = false;

    private Rigidbody2D rb2d;
    private int index;
    private int step = 1;
    private float waitUntil;

    void Start()
    {
        rb2d = GetComponent<Rigidbody2D>();
        if (points != null && points.Length > 0) SetPosition(points[0].position);
        index = points != null && points.Length > 1 ? 1 : 0;
    }

    void FixedUpdate()
    {
        if (points == null || points.Length < 2) return;
        if (Time.time < waitUntil) return;

        Vector2 current = rb2d != null ? rb2d.position : (Vector2)transform.position;
        Vector2 target = points[index].position;
        Vector2 next = Vector2.MoveTowards(current, target, speed * Time.fixedDeltaTime);
        SetPosition(next);

        if ((next - target).sqrMagnitude < 0.0001f)
        {
            waitUntil = Time.time + waitTime;
            NextPoint();
        }
    }

    private void NextPoint()
    {
        if (pingPong)
        {
            if (index + step >= points.Length || index + step < 0) step = -step;
            index += step;
        }
        else
        {
            index = (index + 1) % points.Length;
        }
    }

    private void SetPosition(Vector2 position)
    {
        if (rb2d != null) rb2d.MovePosition(position);
        else transform.position = position;
    }
}
