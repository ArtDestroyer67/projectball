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
    public float grappleRadius = 6f;
    public float defualtPoleCooldown = 1;
    public float cooldown;
    public float speedMultiplier = 1f;
    public float reachMultiplier = 1f;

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
        Gizmos.DrawWireSphere(transform.position, 0.3f);
        Gizmos.DrawWireSphere(transform.position, grappleRadius);
    }
    public void Update(){
        CooldownPole();
    }
    private void CooldownPole(){
        if (cooldown > 0)
        {
            cooldown -= Time.deltaTime;
        }else
            cooldown = 0;
    }
}
