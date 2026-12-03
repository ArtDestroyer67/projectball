using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlatformCarry : MonoBehaviour
{
    public float topNormalThreshold = 0.5f;

    private Rigidbody2D rb2d;
    private Vector2 lastPosition;
    private readonly HashSet<Rigidbody2D> riders = new HashSet<Rigidbody2D>();

    void Awake()
    {
        rb2d = GetComponent<Rigidbody2D>();
        lastPosition = rb2d.position;
    }

    void FixedUpdate()
    {
        Vector2 delta = rb2d.position - lastPosition;
        lastPosition = rb2d.position;

        if (delta != Vector2.zero)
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
        if (other == null || other.bodyType != RigidbodyType2D.Dynamic) return;
        if (other.GetComponent<Player>() == null) return;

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
