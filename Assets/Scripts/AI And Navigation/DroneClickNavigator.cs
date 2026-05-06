using UnityEngine;

[RequireComponent(typeof(DroneControllerAdvanced))]
[RequireComponent(typeof(Rigidbody))]
public class DroneClickNavigator : MonoBehaviour
{
    public enum NavState { Idle, Turning, Flying }

    [Header("Navigation Settings")]
    public LayerMask clickableLayers;
    public float arrivalRadius = 2.0f; 
    public float decelerationDistance = 8.0f; 
    public float navigationSpeed = 1.0f;
    public float hoverHeightOffset = 3.0f;

    [Header("Visual Indicator")]
    public GameObject targetMarkerPrefab;
    private GameObject currentMarker;

    [Header("Status (Read Only)")]
    public NavState currentState = NavState.Idle;

    private DroneControllerAdvanced controller;
    private DroneAI ai;
    private Rigidbody rb;
    private Vector3 targetPosition;
    private Camera mainCam;

    void Start()
    {
        controller = GetComponent<DroneControllerAdvanced>();
        ai = GetComponent<DroneAI>();
        rb = GetComponent<Rigidbody>();
        mainCam = Camera.main;
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            HandleMouseClick();
        }

        if (Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S))
        {
            StopNavigation();
        }
    }

    private void HandleMouseClick()
    {
        if (mainCam == null) return;

        Ray ray = mainCam.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit, 500f, clickableLayers))
        {
            targetPosition = hit.point + hit.normal * 1.5f;
            
            currentState = NavState.Turning; 
            
            controller.isAutonomousMode = true;
            if (!controller.MotorsActive)
            {
                controller.motorsActive = true;
            }

            UpdateVisualMarker();
        }
    }

    void FixedUpdate()
    {
        if (currentState == NavState.Idle || !controller.isAutonomousMode) return;

        Vector3 currentPosFlat = new Vector3(transform.position.x, 0, transform.position.z);
        Vector3 targetPosFlat = new Vector3(targetPosition.x, 0, targetPosition.z);
        
        Vector3 vectorToTargetFlat = targetPosFlat - currentPosFlat;
        float distanceToTarget = vectorToTargetFlat.magnitude;

        if (distanceToTarget <= arrivalRadius || (ai != null && ai.isAvoiding && distanceToTarget <= arrivalRadius + 3.0f))
        {
            StopNavigation();
            return;
        }

        ProcessState(vectorToTargetFlat, distanceToTarget);
    }

    private void ProcessState(Vector3 vectorToTargetFlat, float distance)
    {
        Vector3 directionToTargetFlat = vectorToTargetFlat.normalized;
        Quaternion flatDroneRotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        Vector3 flatForward = flatDroneRotation * Vector3.forward;

        float angleToTarget = Vector3.SignedAngle(flatForward, directionToTargetFlat, Vector3.up);
        float absoluteAngle = Mathf.Abs(angleToTarget);

        if (currentState == NavState.Turning)
        {
            controller.forwardInput = 0f;
            controller.strafeInput = 0f;
            
            controller.yawInput = Mathf.Clamp(angleToTarget / 20f, -1f, 1f);

            if (absoluteAngle <= 8f)
            {
                currentState = NavState.Flying;
            }
        }
        else if (currentState == NavState.Flying)
        {
            if (ai != null && ai.isAvoiding)
            {
                controller.forwardInput = 0f;
                controller.yawInput = 0f;
                return; 
            }

            if (absoluteAngle > 30f && distance > arrivalRadius + 2.0f)
            {
                currentState = NavState.Turning;
                return;
            }

            // Docking Lock: Freeze rotation when very close to prevent 360 spin
            if (distance <= arrivalRadius + 2.5f)
            {
                controller.yawInput = 0f;
            }
            else
            {
                controller.yawInput = Mathf.Clamp(angleToTarget / 30f, -0.7f, 0.7f);
            }

            float speedMultiplier = Mathf.Clamp01((distance - arrivalRadius) / (decelerationDistance - arrivalRadius));
            
            // Smoother deceleration curve
            speedMultiplier = speedMultiplier * speedMultiplier; 
            
            controller.forwardInput = Mathf.Max(navigationSpeed * speedMultiplier, 0.05f);
            controller.strafeInput = 0f;
        }

        controller.targetAltitudeWorld = targetPosition.y + hoverHeightOffset;
    }

    private void StopNavigation()
    {
        if (currentState != NavState.Idle)
        {
            currentState = NavState.Idle;
            controller.isAutonomousMode = false; 
            
            controller.forwardInput = 0f;
            controller.strafeInput = 0f;
            controller.yawInput = 0f;
            
            // Force physics to stop drifting by killing horizontal velocity
            Vector3 currentVel = rb.linearVelocity;
            rb.linearVelocity = new Vector3(0f, currentVel.y, 0f);
            
            if (currentMarker != null)
            {
                Destroy(currentMarker);
            }
        }
    }

    private void UpdateVisualMarker()
    {
        if (targetMarkerPrefab != null)
        {
            if (currentMarker == null)
            {
                currentMarker = Instantiate(targetMarkerPrefab, targetPosition, Quaternion.identity);
            }
            else
            {
                currentMarker.transform.position = targetPosition;
            }
        }
    }
}