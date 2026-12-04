using System.Collections.Generic;
using UnityEngine;

public class PlatformCarry : MonoBehaviour
{
    public float topNormalThreshold = 0.5f;
    [Tooltip("OFF (default): the Player walks relative to the platform by itself (smooth). ON: old behaviour, teleports riders with the platform")]
    public bool teleportCarry = false;

    private Vector3 lastPosition;
    private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();

    void Start()
    {
        lastPosition = transform.position;
    }

    void FixedUpdate()
    {
        Vector2 delta = transform.position - lastPosition;
        lastPosition = transform.position;

        if (teleportCarry && delta != Vector2.zero)
        {
            foreach (Rigidbody2D rider in riders)
            {
                if (rider != null) rider.position += delta;
            }
        }

        riders.Clear();
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        Rigidbody2D other = collision.rigidbody;
        if (other == null || other.GetComponent<Player>() == null) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -topNormalThreshold)
            {
                riders.Add(other);
                return;
            }
        }
    }
}
