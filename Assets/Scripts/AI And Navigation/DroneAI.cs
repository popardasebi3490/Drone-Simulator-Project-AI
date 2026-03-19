using UnityEngine;

[RequireComponent(typeof(DroneSensor))]
[RequireComponent(typeof(Rigidbody))]
public class DroneAI : MonoBehaviour
{
    [Header("AI Settings")]
    public float avoidanceDistance = 15f; 
    public float stopDistance = 5f;     
    public float avoidanceForce = 18f;  
    public float brakingForce = 30f;    

    [HideInInspector] public bool isAvoiding = false; 

    private DroneSensor sensor;
    private Rigidbody rb;
    private DroneControllerAdvanced controller;

    void Start()
    {
        sensor = GetComponent<DroneSensor>();
        rb = GetComponent<Rigidbody>();
        controller = GetComponent<DroneControllerAdvanced>();
    }

    void FixedUpdate()
    {
        isAvoiding = false; 
        
        if (controller == null || !controller.sensorsActive) return;

        HandleAvoidance();
        HandleLateralAvoidance();
        HandleVerticalAvoidance();
        CheckRearCollision();
    }

    private void HandleAvoidance() 
    {
        if (sensor.frontSensor.isObstructed && sensor.frontSensor.distance < avoidanceDistance)
        {
            isAvoiding = true; 
            float avoidanceScale = Mathf.InverseLerp(avoidanceDistance, stopDistance, sensor.frontSensor.distance);
            float dynamicAvoidanceForce = avoidanceForce * avoidanceScale;

            bool canGoRight = !sensor.rightSensor.isObstructed || sensor.rightSensor.distance > avoidanceDistance;
            bool canGoLeft = !sensor.leftSensor.isObstructed || sensor.leftSensor.distance > avoidanceDistance;

            if (canGoRight)
            {
                rb.AddForce(transform.right * dynamicAvoidanceForce, ForceMode.Acceleration);
            }
            else if (canGoLeft)
            {
                rb.AddForce(-transform.right * dynamicAvoidanceForce, ForceMode.Acceleration);
            }
            else
            {
                Vector3 localVelocity = transform.InverseTransformDirection(rb.linearVelocity);
                if (localVelocity.z > 0.1f && sensor.frontSensor.distance < stopDistance)
                {
                    rb.AddForce(-transform.forward * brakingForce, ForceMode.Acceleration);
                }
            }
        }
    }

    private void HandleLateralAvoidance()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(rb.linearVelocity);
        float strafeSpeed = localVelocity.x; 

        if (strafeSpeed > 0.1f && sensor.rightSensor.isObstructed && sensor.rightSensor.distance < stopDistance)
        {
            isAvoiding = true;
            rb.AddForce(-transform.right * brakingForce, ForceMode.Acceleration);
        }
        
        if (strafeSpeed < -0.1f && sensor.leftSensor.isObstructed && sensor.leftSensor.distance < stopDistance)
        {
            isAvoiding = true;
            rb.AddForce(transform.right * brakingForce, ForceMode.Acceleration);
        }
    }

    private void HandleVerticalAvoidance()
    {
        float verticalSpeed = rb.linearVelocity.y;

        if (verticalSpeed > 0.1f && sensor.upSensor.isObstructed && sensor.upSensor.distance < sensor.verticalSensorRange)
        {
            isAvoiding = true;
            rb.AddForce(Vector3.down * brakingForce, ForceMode.Acceleration);
            
            if (controller.isAutonomousMode && controller.targetAltitudeWorld > transform.position.y)
                controller.targetAltitudeWorld = transform.position.y;
        }

        if (verticalSpeed < -0.1f && sensor.downSensor.isObstructed && sensor.downSensor.distance < sensor.verticalSensorRange)
        {
            isAvoiding = true;
            rb.AddForce(Vector3.up * brakingForce, ForceMode.Acceleration);
            
            if (controller.isAutonomousMode && controller.targetAltitudeWorld < transform.position.y)
                controller.targetAltitudeWorld = transform.position.y;
        }
    }
    
    private void CheckRearCollision()
    {
        Vector3 localVelocity = transform.InverseTransformDirection(rb.linearVelocity);
        if (localVelocity.z < -0.1f && sensor.backSensor.isObstructed && sensor.backSensor.distance < stopDistance)
        {
            isAvoiding = true; 
            rb.AddForce(transform.forward * brakingForce, ForceMode.Acceleration);
        }
    }
}