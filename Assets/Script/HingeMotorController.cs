using UnityEngine;

public class HingeMotorController : MonoBehaviour
{
    HingeJoint2D joint;

    public float Speed;

    public bool autoReverseOnLimits = true;

    private void Start()
    {
        joint = GetComponent<HingeJoint2D>();
        joint.useMotor = true;

    }
    private void Update()
    {
        if (autoReverseOnLimits && joint.useLimits) {
            float currentAngle = joint.jointAngle;
            JointAngleLimits2D limits2D = joint.limits;
            
            if (currentAngle <= limits2D.min + 2f &&
                joint.motor.motorSpeed < 0) {
                
                SetMotorSpeed(Mathf.Abs(Speed));

            } else if(currentAngle >= limits2D.max - 2f &&
                joint.motor.motorSpeed > 0)
            {
                SetMotorSpeed(-Mathf.Abs(Speed));

            }
        }
    }

    public void SetMotorSpeed(float speed) { 
        JointMotor2D motor2D = joint.motor;
        motor2D.motorSpeed = speed;
        joint.motor = motor2D;
    }
}
