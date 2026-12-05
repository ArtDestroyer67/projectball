using UnityEngine;
using UnityEngine.Events;

// Sensor door / lift / any mover.
// Player inside the radius -> moves to position 2. Player leaves -> goes back to position 1.
// Put it on the object that should move (a kinematic Rigidbody2D is recommended for solid doors).
//
// Position 1 = where the object is at the start (or the point1 marker).
// Position 2 = the point2 marker, or position 1 + offsetToPoint2 when no marker is set.
// Markers should be separate scene objects (NOT children of the moving object).
public class SensorMover : MonoBehaviour
{
    [Header("Positions")]
    public Transform point1;
    public Transform point2;
    [Tooltip("Used when point2 is empty: position 2 = position 1 + this offset")]
    public Vector2 offsetToPoint2 = new Vector2(0f, 3f);
    public float speed = 4f;

    [Header("Sensor")]
    public float radius = 3f;
    [Tooltip("Center of the sensor circle. Empty = position 1 (stays still while the door moves)")]
    public Transform sensorCenter;

    [Header("Events")]
    public UnityEvent onPlayerEnter;
    public UnityEvent onPlayerExit;
    public UnityEvent onReachPoint2;
    public UnityEvent onReachPoint1;

    private Rigidbody2D rb;
    private Vector2 pos1, pos2, sensorPos;
    private Player player;
    private float nextFindTime;
    private bool wasNear;
    private bool arrived = true;
    private bool lastGoalWasTwo;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        pos1 = point1 != null ? (Vector2)point1.position : (Vector2)transform.position;
        pos2 = point2 != null ? (Vector2)point2.position : pos1 + offsetToPoint2;
        sensorPos = sensorCenter != null ? (Vector2)sensorCenter.position : pos1;
    }

    private void FixedUpdate()
    {
        bool near = PlayerInRange();
        if (near != wasNear)
        {
            wasNear = near;
            if (near) onPlayerEnter.Invoke(); else onPlayerExit.Invoke();
        }

        if (near != lastGoalWasTwo) { lastGoalWasTwo = near; arrived = false; }
        if (arrived) return;   // nothing to do while resting

        Vector2 goal = near ? pos2 : pos1;
        Vector2 current = rb != null ? rb.position : (Vector2)transform.position;
        Vector2 next = Vector2.MoveTowards(current, goal, speed * Time.fixedDeltaTime);

        if (rb != null) rb.MovePosition(next);
        else transform.position = new Vector3(next.x, next.y, transform.position.z);

        if ((next - goal).sqrMagnitude < 0.0001f)
        {
            arrived = true;
            if (near) onReachPoint2.Invoke(); else onReachPoint1.Invoke();
        }
    }

    private bool PlayerInRange()
    {
        if (player == null && Time.time >= nextFindTime)
        {
            nextFindTime = Time.time + 0.5f;   // do not search every physics step
            var gm = Gamemanager.instance;
            player = gm != null ? gm.player : null;
            if (player == null) player = FindFirstObjectByType<Player>();
        }
        if (player == null) return false;
        return ((Vector2)player.transform.position - sensorPos).sqrMagnitude <= radius * radius;
    }

    private void OnDrawGizmosSelected()
    {
        Vector2 p1 = point1 != null ? (Vector2)point1.position : (Application.isPlaying ? pos1 : (Vector2)transform.position);
        Vector2 p2 = point2 != null ? (Vector2)point2.position : p1 + offsetToPoint2;
        Vector2 c = sensorCenter != null ? (Vector2)sensorCenter.position : p1;

        Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.9f);
        Gizmos.DrawWireSphere(c, radius);
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(p1, p2);
        Gizmos.DrawWireSphere(p1, 0.2f);
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(p2, 0.2f);
    }
}
