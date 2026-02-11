using UnityEngine;

[RequireComponent(typeof(DroneControllerAdvanced))]
[RequireComponent(typeof(DroneSensor))]
public class DroneAutoPilot : MonoBehaviour
{
    [Header("Setări Navigație")]
    public Transform[] waypoints; 
    public float waypointTolerance = 3f; 
    public float yawSpeed = 1.0f; 
    public float fullYawAngle = 45f; 

    [Header("Referințe")]
    private DroneControllerAdvanced controller;
    private DroneSensor sensor; 
    private DroneAI ai; 

    private int currentWaypointIndex = 0;

    void Start()
    {
        controller = GetComponent<DroneControllerAdvanced>();
        sensor = GetComponent<DroneSensor>();
        ai = GetComponent<DroneAI>(); 
    }

    void FixedUpdate()
    {
        if (!controller.isAutonomousMode || !controller.MotorsActive)
        {
            currentWaypointIndex = 0; 
            return;
        }

        if (waypoints == null || waypoints.Length == 0 || currentWaypointIndex >= waypoints.Length)
        {
            StopAutopilot("Misiune terminată");
            return;
        }

        Transform target = waypoints[currentWaypointIndex];
        Vector3 directionToTarget = target.position - transform.position;
        
        float verticalSpeed = controller.altitudeAdjustSpeed; 
        controller.targetAltitudeWorld = Mathf.MoveTowards(controller.targetAltitudeWorld, target.position.y, verticalSpeed * Time.fixedDeltaTime);

        Vector3 horizontalDirection = new Vector3(directionToTarget.x, 0, directionToTarget.z).normalized;
        float angleToTarget = 0f;
        
        if (horizontalDirection.sqrMagnitude > 0.01f)
        {
            angleToTarget = Vector3.SignedAngle(transform.forward, horizontalDirection, Vector3.up);
        }

        if (ai != null && ai.isAvoiding)
        {
            controller.forwardInput = 0f;
            controller.yawInput = 0f;
        }
        else 
        {
            float yawSignal = Mathf.Clamp(angleToTarget / fullYawAngle, -1f, 1f);
            controller.yawInput = yawSignal * yawSpeed;

            float alignment = Mathf.InverseLerp(90f, 0f, Mathf.Abs(angleToTarget));
            float desiredSpeed = 1.0f; 
            
            // --- AICI AM CORECTAT NUMELE ---
            if (sensor.frontSensor.isObstructed && sensor.frontSensor.distance < ai.avoidanceDistance)
            {
                desiredSpeed = Mathf.InverseLerp(ai.stopDistance, ai.avoidanceDistance, sensor.frontSensor.distance);
            }
            // ------------------------------

            controller.forwardInput = Mathf.Clamp01(alignment) * desiredSpeed;
        }
        
        float distanceToTarget = Vector3.Distance(
            new Vector3(transform.position.x, target.position.y, transform.position.z), 
            target.position
        );

        if (distanceToTarget < waypointTolerance)
        {
            currentWaypointIndex++;
            Debug.Log("AUTOPILOT: Am ajuns la waypoint. Trec la următorul: " + currentWaypointIndex);
        }
    }

    void StopAutopilot(string reason)
    {
        Debug.Log("AUTOPILOT: " + reason + ". Trec pe control manual.");
        controller.isAutonomousMode = false;
        controller.forwardInput = 0;
        controller.yawInput = 0;
        controller.targetAltitudeWorld = transform.position.y;
    }
}