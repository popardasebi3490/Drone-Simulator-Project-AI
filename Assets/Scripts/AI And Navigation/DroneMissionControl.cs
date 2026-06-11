using UnityEngine;

[RequireComponent(typeof(DroneControllerAdvanced))]
[RequireComponent(typeof(DroneGPS))] 
public class DroneMissionControl : MonoBehaviour
{
    public enum State 
    { 
        Idle, TakeOff, TravelToPickup, AlignPickup, DescendPickup, 
        Grabbing, AscendWithPackage, TravelToDrop, AlignDrop, DescendDrop, Dropping 
    }

    [Header("Mission Configuration")]
    public Transform dropZone;
    public float searchRadius = 50f;
    public LayerMask pickupLayer; 

    [Header("Flight Parameters")]
    public float safeAltitude = 8.0f;
    public float travelSpeed = 8.0f; 
    public float descendSpeed = 3.0f; 
    public float packageDragMultiplier = 2.5f; 

    [Header("PID Centering")]
    public float Kp = 2.5f; 
    public float Kd = 1.2f; 

    [Header("Status (Read Only)")]
    public State currentState = State.Idle;
    
    private Transform currentTargetPackage;
    private DroneControllerAdvanced controller;
    private DroneGrabber grabber;
    private Rigidbody rb;
    private DroneGPS gps; 
    private float originalWindResistance;

    void Start()
    {
        controller = GetComponent<DroneControllerAdvanced>();
        grabber = GetComponentInChildren<DroneGrabber>();
        rb = GetComponent<Rigidbody>();
        gps = GetComponent<DroneGPS>(); 
        originalWindResistance = controller.windResistance;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.G) && currentState == State.Idle)
        {
            FindAndStartMission();
        }
    }

    // FUNCȚIA NOUĂ CARE AFIȘEAZĂ TOT CE FACE DRONA ÎN CONSOLĂ
    private void ChangeState(State newState)
    {
        if (currentState != newState)
        {
            Debug.Log($"[MissionControl] Pas executat: {currentState} -> Trecere la: {newState}");
            currentState = newState;
        }
    }

    void FixedUpdate()
    {
        if (currentState == State.Idle) return;

        float currentKp = Kp;
        if (WeatherManager.Instance != null && WeatherManager.Instance.enableRain)
        {
            currentKp = Kp * 0.6f; 
        }

        Vector3 myPos = GetPerceivedPosition();

        switch (currentState)
        {
            case State.TakeOff:
                ExecuteAscend(myPos, safeAltitude, State.TravelToPickup, currentKp);
                break;
            case State.TravelToPickup:
                ExecuteTravel(myPos, currentTargetPackage.position, State.AlignPickup);
                break;
            case State.AlignPickup:
                ExecuteAlign(myPos, currentTargetPackage.position, State.DescendPickup, currentKp);
                break;
            case State.DescendPickup:
                ExecuteDescend(myPos, currentTargetPackage.position, currentTargetPackage.position.y, true, currentKp); 
                break;
            case State.Grabbing:
                if (grabber.TryGrab()) 
                {
                    controller.windResistance = originalWindResistance * packageDragMultiplier;
                    ChangeState(State.AscendWithPackage);
                }
                else
                {
                    ChangeState(State.AscendWithPackage); 
                }
                break;
            case State.AscendWithPackage:
                ExecuteAscend(myPos, safeAltitude, State.TravelToDrop, currentKp);
                break;
            case State.TravelToDrop:
                ExecuteTravel(myPos, dropZone.position, State.AlignDrop);
                break;
            case State.AlignDrop:
                ExecuteAlign(myPos, dropZone.position, State.DescendDrop, currentKp);
                break;
            case State.DescendDrop:
                ExecuteDescend(myPos, dropZone.position, dropZone.position.y + 1.0f, false, currentKp);
                break;
            case State.Dropping:
                grabber.Release();
                controller.windResistance = originalWindResistance; 
                StopMission();
                break;
        }
    }

    private Vector3 GetPerceivedPosition()
    {
        if (gps != null && gps.enabled)
        {
            Vector3 noisyPos = gps.GetCurrentPosition();
            if (gps.signalIntegrity < 50f)
            {
                noisyPos += gps.currentDrift * 3f; 
            }
            return new Vector3(noisyPos.x, transform.position.y, noisyPos.z);
        }
        return transform.position;
    }

    private void ExecuteAscend(Vector3 myPos, float targetY, State nextState, float dynamicKp)
    {
        controller.isAutonomousMode = true;
        controller.targetAltitudeWorld = targetY;
        
        ApplyPositionPID(myPos, new Vector3(myPos.x, targetY, myPos.z), dynamicKp);

        if (Mathf.Abs(transform.position.y - targetY) < 1.0f)
        {
            ChangeState(nextState);
        }
    }

    private void ExecuteTravel(Vector3 myPos, Vector3 targetPos, State nextState)
    {
        controller.targetAltitudeWorld = safeAltitude;

        Vector3 dir = (targetPos - myPos).normalized;
        float dist = Vector2.Distance(new Vector2(myPos.x, myPos.z), new Vector2(targetPos.x, targetPos.z));
        Vector3 localDir = transform.InverseTransformDirection(dir);
        
        controller.yawInput = Mathf.Clamp(localDir.x * 2f, -1f, 1f); 
        controller.forwardInput = Mathf.Clamp(localDir.z * (travelSpeed / 5f), 0.2f, 1.0f); 

        if (dist < 4.0f) ChangeState(nextState);
    }

    private void ExecuteAlign(Vector3 myPos, Vector3 targetPos, State nextState, float dynamicKp)
    {
        controller.targetAltitudeWorld = safeAltitude;
        ApplyPositionPID(myPos, targetPos, dynamicKp); 

        float dist = Vector2.Distance(new Vector2(myPos.x, myPos.z), new Vector2(targetPos.x, targetPos.z));
        float speed = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude;

        if (dist < 0.8f && speed < 1.5f) ChangeState(nextState);
    }

    private void ExecuteDescend(Vector3 myPos, Vector3 targetPos, float targetY, bool waitForGrab, float dynamicKp)
    {
        ApplyPositionPID(myPos, targetPos, dynamicKp);
        controller.targetAltitudeWorld -= descendSpeed * Time.fixedDeltaTime;

        if (waitForGrab)
        {
            float verticalDist = Mathf.Abs(transform.position.y - targetY);

            if (grabber.IsTouchingPackage() || verticalDist < 0.9f)
            {
                controller.targetAltitudeWorld = transform.position.y; 
                ChangeState(State.Grabbing);
            }
            else if (transform.position.y < targetY - 1.5f) 
            {
                Debug.LogWarning("[MissionControl] Cutia a fost ratată! Re-aliniere...");
                ChangeState(State.AlignPickup); 
            }
        }
        else 
        {
            if (transform.position.y <= targetY + 0.5f) ChangeState(State.Dropping);
        }
    }

    private void ApplyPositionPID(Vector3 myPos, Vector3 targetPos, float currentKp)
    {
        Vector3 error = targetPos - myPos; 
        Vector3 localError = transform.InverseTransformDirection(error);
        Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);

        float fwd = (localError.z * currentKp) - (localVel.z * Kd);
        float str = (localError.x * currentKp) - (localVel.x * Kd);

        controller.forwardInput = Mathf.Clamp(fwd, -1f, 1f);
        controller.strafeInput = Mathf.Clamp(str, -1f, 1f);
        controller.yawInput = 0; 
    }

    private void FindAndStartMission()
    {
        if (!controller.MotorsActive) 
        { 
            controller.motorsActive = true; 
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, searchRadius, pickupLayer);
        if (hits.Length > 0)
        {
            currentTargetPackage = hits[0].transform;
            controller.isAutonomousMode = true;
            controller.SetPrecisionMode(true); 
            
            Debug.Log($"[MissionControl] Am găsit pachetul: {currentTargetPackage.name}. Încep misiunea!");
            ChangeState(State.TakeOff);
        }
        else
        {
            Debug.LogWarning("[MissionControl] Niciun pachet detectat în apropiere!");
        }
    }

    private void StopMission()
    {
        controller.isAutonomousMode = false;
        controller.forwardInput = 0;
        controller.strafeInput = 0;
        controller.SetPrecisionMode(false);
        Debug.Log("[MissionControl] Misiune îndeplinită cu succes!");
        ChangeState(State.Idle);
    }
}