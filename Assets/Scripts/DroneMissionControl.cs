using UnityEngine;

[RequireComponent(typeof(DroneControllerAdvanced))]
// Nu e obligatoriu, dar e bine să îl avem dacă vrem bruiaj
[RequireComponent(typeof(DroneGPS))] 
public class DroneMissionControl : MonoBehaviour
{
    public enum State 
    { 
        Idle, TakeOff, TravelToPickup, AlignPickup, DescendPickup, 
        Grabbing, AscendWithPackage, TravelToDrop, AlignDrop, DescendDrop, Dropping 
    }

    [Header("Misiune")]
    public Transform dropZone;
    public float searchRadius = 50f;
    public LayerMask pickupLayer; 

    [Header("Parametri Zbor")]
    public float safeAltitude = 8.0f;
    public float travelSpeed = 5.0f;
    public float descendSpeed = 1.0f;

    [Header("PID Centrare")]
    public float Kp = 1.0f; 
    public float Kd = 0.8f; 

    public State currentState = State.Idle;
    private Transform currentTargetPackage;
    private DroneControllerAdvanced controller;
    private DroneGrabber grabber;
    private Rigidbody rb;
    private DroneGPS gps; // --- Referință GPS ---

    void Start()
    {
        controller = GetComponent<DroneControllerAdvanced>();
        grabber = GetComponentInChildren<DroneGrabber>();
        rb = GetComponent<Rigidbody>();
        gps = GetComponent<DroneGPS>(); // --- Luăm GPS-ul ---
        
        if(GetComponent<DroneAI>()) GetComponent<DroneAI>().enabled = false;
        if(GetComponent<DroneAutoPilot>()) GetComponent<DroneAutoPilot>().enabled = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.G) && currentState == State.Idle)
        {
            FindAndStartMission();
        }
    }

    void FixedUpdate()
    {
        if (currentState == State.Idle) return;

        // --- OBȚINEM POZIȚIA "PERCEPUTĂ" ---
        // Dacă GPS-ul e bruiat, 'myPos' va fi greșită, iar drona va zbura strâmb.
        Vector3 myPos = GetPerceivedPosition();
        // -----------------------------------

        switch (currentState)
        {
            case State.TakeOff:
                ExecuteAscend(myPos, safeAltitude, State.TravelToPickup);
                break;

            case State.TravelToPickup:
                ExecuteTravel(myPos, currentTargetPackage.position, State.AlignPickup);
                break;

            case State.AlignPickup:
                ExecuteAlign(myPos, currentTargetPackage.position, State.DescendPickup);
                break;

            case State.DescendPickup:
                ExecuteDescend(myPos, currentTargetPackage.position, currentTargetPackage.position.y, true); 
                break;

            case State.Grabbing:
                if (grabber.TryGrab()) currentState = State.AscendWithPackage;
                break;

            case State.AscendWithPackage:
                ExecuteAscend(myPos, safeAltitude, State.TravelToDrop);
                break;

            case State.TravelToDrop:
                ExecuteTravel(myPos, dropZone.position, State.AlignDrop);
                break;

            case State.AlignDrop:
                ExecuteAlign(myPos, dropZone.position, State.DescendDrop);
                break;

            case State.DescendDrop:
                ExecuteDescend(myPos, dropZone.position, dropZone.position.y + 1.0f, false);
                break;

            case State.Dropping:
                grabber.Release();
                StopMission();
                break;
        }
    }

    // --- Helper pentru GPS ---
    Vector3 GetPerceivedPosition()
    {
        // Dacă avem modul GPS și e activ, îl folosim. Altfel, folosim adevărul.
        if (gps != null && gps.enabled)
        {
            // Păstrăm Y-ul real (barometru), bruiem doar X/Z (GPS)
            Vector3 noisyPos = gps.GetCurrentPosition();
            return new Vector3(noisyPos.x, transform.position.y, noisyPos.z);
        }
        return transform.position;
    }

    // --- LOGICA DE NAVIGARE (Folosește myPos în loc de transform.position) ---

    void ExecuteAscend(Vector3 myPos, float targetY, State nextState)
    {
        controller.isAutonomousMode = true;
        controller.targetAltitudeWorld = targetY;
        
        // Ne centrăm pe noi înșine (X,Z) ca să urcăm drept
        ApplyPositionPID(myPos, new Vector3(myPos.x, targetY, myPos.z));

        if (Mathf.Abs(transform.position.y - targetY) < 0.5f)
        {
            currentState = nextState;
        }
    }

    void ExecuteTravel(Vector3 myPos, Vector3 targetPos, State nextState)
    {
        controller.targetAltitudeWorld = safeAltitude;

        Vector3 dir = (targetPos - myPos).normalized;
        float dist = Vector2.Distance(new Vector2(myPos.x, myPos.z), new Vector2(targetPos.x, targetPos.z));

        Vector3 localDir = transform.InverseTransformDirection(dir);
        controller.forwardInput = 1.0f; 
        controller.yawInput = Mathf.Clamp(localDir.x * 2f, -1f, 1f); 

        if (dist < 5.0f) currentState = nextState;
    }

    void ExecuteAlign(Vector3 myPos, Vector3 targetPos, State nextState)
    {
        controller.targetAltitudeWorld = safeAltitude;
        ApplyPositionPID(myPos, targetPos); // PID folosește poziția bruiată!

        float dist = Vector2.Distance(new Vector2(myPos.x, myPos.z), new Vector2(targetPos.x, targetPos.z));
        float speed = new Vector2(rb.linearVelocity.x, rb.linearVelocity.z).magnitude;

        if (dist < 0.2f && speed < 0.2f) currentState = nextState;
    }

    void ExecuteDescend(Vector3 myPos, Vector3 targetPos, float targetY, bool waitForGrab)
    {
        // Continuăm centrarea (bruiată) în timp ce coborâm
        ApplyPositionPID(myPos, targetPos);

        controller.targetAltitudeWorld -= descendSpeed * Time.fixedDeltaTime;

        if (waitForGrab)
        {
            if (grabber.IsTouchingPackage())
            {
                controller.targetAltitudeWorld = transform.position.y; 
                currentState = State.Grabbing;
            }
            // Siguranță (folosim Y real, nu GPS, pentru altitudine)
            else if (transform.position.y < targetY - 0.5f)
            {
                Debug.Log("Ratat (Posibil bruiaj)! Urc înapoi.");
                currentState = State.AlignPickup; 
            }
        }
        else 
        {
            if (transform.position.y <= targetY) currentState = State.Dropping;
        }
    }

    void ApplyPositionPID(Vector3 myPos, Vector3 targetPos)
    {
        // Eroarea este calculată greșit intenționat dacă GPS-ul minte
        Vector3 error = targetPos - myPos; 
        Vector3 localError = transform.InverseTransformDirection(error);
        Vector3 localVel = transform.InverseTransformDirection(rb.linearVelocity);

        float fwd = (localError.z * Kp) - (localVel.z * Kd);
        float str = (localError.x * Kp) - (localVel.x * Kd);

        controller.forwardInput = Mathf.Clamp(fwd, -1f, 1f);
        controller.strafeInput = Mathf.Clamp(str, -1f, 1f);
        controller.yawInput = 0; 
    }

    void FindAndStartMission()
    {
        if (!controller.MotorsActive) { Debug.LogWarning("Pornește motoarele!"); return; }

        // Scanarea inițială este "magică" (simulăm că operatorul dă coordonatele)
        // Deci aici folosim transform.position real pentru a găsi cutia
        Collider[] hits = Physics.OverlapSphere(transform.position, searchRadius, pickupLayer);
        if (hits.Length > 0)
        {
            currentTargetPackage = hits[0].transform;
            Debug.Log("Misiune începută! Ținta: " + currentTargetPackage.name);
            
            controller.isAutonomousMode = true;
            controller.SetPrecisionMode(true); 
            currentState = State.TakeOff;
        }
        else
        {
            Debug.LogWarning("Nu am găsit niciun pachet (Verifică Layer-ul!)");
        }
    }

    void StopMission()
    {
        controller.isAutonomousMode = false;
        controller.forwardInput = 0;
        controller.strafeInput = 0;
        controller.SetPrecisionMode(false);
        
        if(GetComponent<DroneAI>()) GetComponent<DroneAI>().enabled = true;
        if(GetComponent<DroneAutoPilot>()) GetComponent<DroneAutoPilot>().enabled = true;

        currentState = State.Idle;
        Debug.Log("Misiune Completă.");
    }
}