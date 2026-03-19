using UnityEngine;
using System.Linq;

[RequireComponent(typeof(DroneControllerAdvanced))]
[RequireComponent(typeof(DroneSensor))]
public class DroneAutoPilot : MonoBehaviour
{
    [Header("Navigation Settings")]
    public Transform[] waypoints; 
    public float waypointTolerance = 6f; 
    public float yawSpeed = 1.0f; 
    public float fullYawAngle = 45f; 

    [Header("Safety Settings")]
    [Range(0.2f, 1f)]
    public float maxAutonomousSpeed = 0.5f; 
    public float minimumGroundClearance = 2.0f; 

    private DroneControllerAdvanced controller;
    private DroneSensor sensor; 
    private DroneAI ai; 
    private Rigidbody rb; 

    private int currentWaypointIndex = 0;
    private float previousDistance2D = float.MaxValue; 

    void Start()
    {
        controller = GetComponent<DroneControllerAdvanced>();
        sensor = GetComponent<DroneSensor>();
        ai = GetComponent<DroneAI>(); 
        rb = GetComponent<Rigidbody>();

        if (waypoints != null && waypoints.Length > 0)
        {
            waypoints = waypoints.OrderBy(wp => wp.name).ToArray();
        }
    }

    void FixedUpdate()
    {
        if (!controller.isAutonomousMode || !controller.MotorsActive)
        {
            currentWaypointIndex = 0; 
            controller.SetPrecisionMode(false); 
            previousDistance2D = float.MaxValue; 
            return;
        }

        if (waypoints == null || waypoints.Length == 0 || currentWaypointIndex >= waypoints.Length)
        {
            StopAutopilot("Mission Complete");
            return;
        }

        Transform target = waypoints[currentWaypointIndex];
        Vector3 directionToTarget = target.position - transform.position;
        
        float groundY = controller.GetGroundY();
        float safeTargetY = Mathf.Max(target.position.y, groundY + minimumGroundClearance);
        
        controller.targetAltitudeWorld = Mathf.MoveTowards(
            controller.targetAltitudeWorld, 
            safeTargetY, 
            controller.altitudeAdjustSpeed * Time.fixedDeltaTime
        );

        Vector2 dronePos2D = new Vector2(transform.position.x, transform.position.z);
        Vector2 targetPos2D = new Vector2(target.position.x, target.position.z);
        float distance2D = Vector2.Distance(dronePos2D, targetPos2D);

        Vector3 horizontalDirection = new Vector3(directionToTarget.x, 0, directionToTarget.z).normalized;
        Vector3 flatForward = new Vector3(transform.forward.x, 0, transform.forward.z).normalized;
        
        float avoidDist = (ai != null) ? ai.avoidanceDistance : 15f;
        float stopDist = 3f; 
        bool isEmergencyStop = false;

        if (sensor.frontSensor.isObstructed && sensor.frontSensor.distance < avoidDist)
        {
            if (Vector3.Distance(sensor.frontSensor.hitPoint, target.position) > 3f)
            {
                if (sensor.frontSensor.distance <= stopDist)
                {
                    isEmergencyStop = true;
                }
                else
                {
                    float urgency = 1.0f - (sensor.frontSensor.distance / avoidDist);
                    Vector3 rightPath = transform.right;
                    Vector3 leftPath = -transform.right;

                    float rightDot = Vector3.Dot(horizontalDirection, rightPath);
                    Vector3 escapePath = (rightDot > 0) ? rightPath : leftPath;

                    if (escapePath == rightPath && sensor.rightSensor.isObstructed) escapePath = leftPath;
                    if (escapePath == leftPath && sensor.leftSensor.isObstructed) escapePath = rightPath;

                    horizontalDirection = Vector3.Slerp(horizontalDirection, escapePath, urgency * 1.5f).normalized;
                }
            }
        }

        float angleToTarget = 0f;
        if (horizontalDirection.sqrMagnitude > 0.01f)
        {
            angleToTarget = Vector3.SignedAngle(flatForward, horizontalDirection, Vector3.up);
        }

        if (isEmergencyStop)
        {
            controller.SetPrecisionMode(true);
            controller.forwardInput = 0f;
            controller.yawInput = 0f;

            Vector3 currentVel = rb.linearVelocity;
            Vector3 horizontalVel = new Vector3(currentVel.x, 0, currentVel.z);
            horizontalVel = Vector3.Lerp(horizontalVel, Vector3.zero, Time.fixedDeltaTime * 10f);
            
            rb.linearVelocity = new Vector3(horizontalVel.x, currentVel.y, horizontalVel.z);
            rb.angularVelocity = Vector3.Lerp(rb.angularVelocity, Vector3.zero, Time.fixedDeltaTime * 10f);
        }
        else 
        {
            controller.SetPrecisionMode(false); 

            float targetYaw = Mathf.Clamp(angleToTarget / fullYawAngle, -1f, 1f);
            controller.yawInput = targetYaw * yawSpeed;

            float currentDesiredSpeed = maxAutonomousSpeed;

            if (distance2D < 15f)
            {
                float speedMultiplier = Mathf.Max(0.1f, distance2D / 15f);
                currentDesiredSpeed *= speedMultiplier;
            }

            if (distance2D < 10f && Mathf.Abs(angleToTarget) > 30f)
            {
                currentDesiredSpeed = 0f;
            }

            controller.forwardInput = currentDesiredSpeed;
        }
        
        bool reachedByDistance = distance2D <= waypointTolerance;
        bool passedBy = (distance2D < 15f && distance2D > previousDistance2D && Mathf.Abs(angleToTarget) > 90f);

        if (reachedByDistance || passedBy)
        {
            currentWaypointIndex++;
            previousDistance2D = float.MaxValue; 
        }
        else
        {
            previousDistance2D = distance2D; 
        }
    }

    private void StopAutopilot(string reason)
    {
        controller.isAutonomousMode = false;
        controller.SetPrecisionMode(false);
        controller.forwardInput = 0;
        controller.yawInput = 0;
        controller.targetAltitudeWorld = transform.position.y;
        previousDistance2D = float.MaxValue;
    }
}