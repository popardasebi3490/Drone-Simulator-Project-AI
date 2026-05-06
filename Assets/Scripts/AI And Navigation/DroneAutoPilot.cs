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

    // Reference to the Click Navigator for Control Arbitration
    private DroneClickNavigator clickNav;

    private int currentWaypointIndex = 0;
    private float previousDistance2D = float.MaxValue;

    void Start()
    {
        controller = GetComponent<DroneControllerAdvanced>();
        sensor = GetComponent<DroneSensor>();
        ai = GetComponent<DroneAI>();
        rb = GetComponent<Rigidbody>();

        clickNav = GetComponent<DroneClickNavigator>();

        if (waypoints != null && waypoints.Length > 0)
        {
            waypoints = waypoints.OrderBy(wp => wp.name).ToArray();
        }
    }

    void FixedUpdate()
    {
        // CONTROL ARBITRATION: Yield to Click Navigation
        // If the Click Navigator is currently doing something, the Autopilot must sleep.
        if (clickNav != null && clickNav.currentState != DroneClickNavigator.NavState.Idle)
        {
            return;
        }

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

            // Anti-spin: only apply yaw if the drone is further than 3 meters from the center
            if (distance2D > 3.0f)
            {
                float targetYaw = Mathf.Clamp(angleToTarget / fullYawAngle, -1f, 1f);
                controller.yawInput = targetYaw * yawSpeed;
            }
            else
            {
                controller.yawInput = 0f;
            }

            float currentDesiredSpeed = maxAutonomousSpeed;

            // Smooth braking only in the last 10 meters, keeping a minimum speed of 40%
            if (distance2D < 10f)
            {
                float speedMultiplier = Mathf.Clamp(distance2D / 10f, 0.4f, 1.0f);
                currentDesiredSpeed *= speedMultiplier;
            }

            // Brake only for sharp corners, reducing speed instead of stopping completely
            if (distance2D < 15f && Mathf.Abs(angleToTarget) > 35f)
            {
                currentDesiredSpeed *= 0.3f;
                controller.SetPrecisionMode(true);
                controller.yawInput = 0f; // ADDED THIS TO PREVENT SPINNING
            }

            controller.forwardInput = currentDesiredSpeed;
        }

        // Waypoint validation (Distance 2D + Altitude validation)
        float altitudeDiff = Mathf.Abs(transform.position.y - safeTargetY);
        bool reachedByDistance = distance2D <= waypointTolerance && altitudeDiff <= 2f;

        // Strict passed-by condition
        bool passedBy = (distance2D < waypointTolerance + 2f && distance2D > previousDistance2D && Mathf.Abs(angleToTarget) > 100f);

        if (reachedByDistance || passedBy)
        {
            Debug.Log($"[AutoPilot] Waypoint {currentWaypointIndex} reached! Moving to next...");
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
        Debug.Log($"[AutoPilot] Stopped: {reason}");
        controller.isAutonomousMode = false;
        controller.SetPrecisionMode(false);
        controller.forwardInput = 0;
        controller.yawInput = 0;
        controller.targetAltitudeWorld = transform.position.y;
        previousDistance2D = float.MaxValue;
    }
}