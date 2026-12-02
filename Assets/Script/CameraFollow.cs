using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform Target;
    public Vector3 offset = new Vector3(0,0,-10);

    private void Update()
    {
        if (Target != null) { 
            transform.position = 
                Vector3.Lerp(
                    transform.position,
                    Target.position + offset,0.1f);
        }
    }
}
