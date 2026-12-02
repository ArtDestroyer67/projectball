using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

public class CollisionDamage : MonoBehaviour
{
    public int damage = 1;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.GetComponent<Collider2D>().CompareTag("Player"))
        {
            Debug.Log("Take Damage!!!");
            bool isDeath = Gamemanager.instance.TakeDamage(damage);

            if (isDeath)
            {
                Destroy(collision.gameObject);
            }
            else
            {
                Gamemanager.instance.ResetPosition();
            }            
        }
    }
}
