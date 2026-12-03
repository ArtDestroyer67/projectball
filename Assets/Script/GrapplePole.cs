using System.Collections.Generic;
using UnityEngine;

public enum PoleType
{
    Red_Dash,
    Green_Impulse
}

public class GrapplePole : MonoBehaviour
{
    public static List<GrapplePole> All = new List<GrapplePole>();

    public PoleType type;

    void OnEnable()
    {
        All.Add(this);
    }

    void OnDisable()
    {
        All.Remove(this);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = type == PoleType.Red_Dash ? Color.red : Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.3f);
    }
}
