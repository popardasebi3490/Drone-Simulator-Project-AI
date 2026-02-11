using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Rigidbody))]
public class DroneControllerAdvanced : MonoBehaviour
{
    [System.Serializable]
    public class RotorPart
    {
        public Transform rotorTransform;
        public Animator rotorAnimator;
        public bool clockwise;
    }

    [Header("Rotor Parts")]
    public RotorPart[] rotors;

    // --- MODIFICARE: Aceste variabile acum sunt doar informative (Read-Only) ---
    // Nu le mai folosim sa suprascriem Rigidbody-ul.
    [Header("Physics (Set from Rigidbody Component)")]
    public float mass; 
    public float linearDamping;
    public float angularDamping;

    [Header("Weather Interaction")]
    public float windResistance = 1.0f; 

    [Header("Thrust & Altitude")]
    public float maxRotorThrust = 12f;
    public float throttleLag = 0.5f;
    public float defaultHoverHeight = 3f;
    public float hoverKp = 22f;
    public float hoverKd = 6f;

    [Header("Control")]
    public float maxTilt = 20f;
    public float tiltResponsiveness = 5.0f;
    public float translationalForce = 18f;
    public float yawPower = 4.0f;
    public float selfLeveling = 3f;
    public float activeBrakingPower = 3.0f;
    public float brakingTiltMultiplier = 1.5f;

    [Header("Manual Altitude Adjust")]
    public float altitudeAdjustSpeed = 5.0f;

    [Header("Camera & Visuals")]
    public float rotorIdleSpeed = 0.3f;
    public float rotorMaxSpeed = 1.2f;
    public float rotorSmooth = 3f;
    public Transform droneCamera;
    public Vector3 cameraOffset = new Vector3(0, 4.5f, -9f);
    public float cameraSmooth = 6f;
    public float cameraLag = 0.15f;
    public Slider thrustSlider;
    public float cameraFOV = 70f;

    [Header("Status")]
    public bool motorsActive = false;
    public bool MotorsActive => motorsActive;

    public bool sensorsActive = true;

    private Rigidbody rb;
    public float forwardInput, strafeInput, yawInput;
    private float currentThrottleNormalized = 0f;
    private float rotorAnimSpeed;
    public float targetAltitudeWorld = 0f;
    private float groundYAtStart = 0f;
    private float attachedMass = 0f;
    private float originalHoverKp;
    private bool isPreciseMode = false;
    private Vector3 cameraVelocity;
    private float cameraYaw = 0f;
    [SerializeField] private float cameraPitch = 15f;
    [SerializeField] private float cameraPitchNeutral = 15f;
    private float cameraPitchSpeed = 50f;
    private LayerMask groundCheckMask;
    
    private DroneGPS gps;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        // --- SCHIMBARE MAJORA AICI ---
        // Nu mai suprascriem Rigidbody-ul. Il lasam sa fie sef.
        // In schimb, actualizam variabilele din script sa arate ce e pe Rigidbody (pentru debug).
        mass = rb.mass;
        linearDamping = rb.linearDamping;
        angularDamping = rb.angularDamping;

        rb.useGravity = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        groundYAtStart = transform.position.y;
        targetAltitudeWorld = transform.position.y;

        if (droneCamera != null)
            droneCamera.GetComponent<Camera>().fieldOfView = cameraFOV;

        groundCheckMask = ~LayerMask.GetMask(LayerMask.LayerToName(gameObject.layer));
        originalHoverKp = hoverKp;
        
        gps = GetComponent<DroneGPS>();
    }

    [HideInInspector] public bool isAutonomousMode = false;

    void FixedUpdate()
    {
        ReadInputs();

        if (motorsActive)
        {
            UpdateTargetAltitude();
            AltitudeControlAndThrust();
            
            if (isPreciseMode)
                ApplyPrecisionForces();
            else
            {
                ApplyTranslationalForces(); 
                ApplyTiltRealistic();
            }
            
            ApplyYaw();
            ApplyActiveBraking();
        }
        else
        {
            currentThrottleNormalized = Mathf.MoveTowards(currentThrottleNormalized, 0f, Time.fixedDeltaTime / Mathf.Max(0.0001f, throttleLag));
        }

        AnimateRotors();
        UpdateCamera();
        UpdateUI();
    }

    void ReadInputs()
    {
        if (Input.GetKeyDown(KeyCode.T)) isAutonomousMode = !isAutonomousMode;
        if (Input.GetKeyDown(KeyCode.V)) { sensorsActive = !sensorsActive; Debug.Log("Senzori: " + sensorsActive); }

        if (isAutonomousMode) return;

        if (Input.GetKeyDown(KeyCode.R))
        {
            motorsActive = !motorsActive;
            if (motorsActive)
            {
                float groundY = GetGroundY();
                targetAltitudeWorld = groundY + defaultHoverHeight;
            }
        }

        forwardInput = Input.GetAxis("Vertical");
        strafeInput = Input.GetAxis("Horizontal");
        yawInput = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);

        float pitchChange = 0f;
        if (Input.GetKey(KeyCode.Keypad8)) pitchChange = 1f;
        if (Input.GetKey(KeyCode.Keypad2)) pitchChange = -1f;

        if (pitchChange != 0f)
            cameraPitch += pitchChange * cameraPitchSpeed * Time.fixedDeltaTime;
        else
            cameraPitch = Mathf.Lerp(cameraPitch, cameraPitchNeutral, Time.fixedDeltaTime * 2f);

        cameraPitch = Mathf.Clamp(cameraPitch, -30f, 80f);
    }

    void UpdateTargetAltitude()
    {
        if (isAutonomousMode || !motorsActive) return;
        if (Input.GetKey(KeyCode.Space)) targetAltitudeWorld += altitudeAdjustSpeed * Time.fixedDeltaTime;
        else if (Input.GetKey(KeyCode.C)) targetAltitudeWorld -= altitudeAdjustSpeed * Time.fixedDeltaTime;
        if (targetAltitudeWorld < GetGroundY() + 0.5f) targetAltitudeWorld = GetGroundY() + 0.5f;
    }

    void AltitudeControlAndThrust()
    {
        if (rotors == null || rotors.Length == 0) return;

        float verticalVel = rb.linearVelocity.y;
        float heightError = targetAltitudeWorld - transform.position.y;
        
        // Folosim rb.mass direct, ca sa fim siguri
        float totalMass = rb.mass + attachedMass;
        float weight = totalMass * Mathf.Abs(Physics.gravity.y);
        float tiltCompensation = Vector3.Dot(transform.up, Vector3.up);
        float compensatedWeight = weight / Mathf.Max(0.1f, tiltCompensation);
        float pd = heightError * hoverKp - verticalVel * hoverKd;
        float totalUpForce = Mathf.Max(0f, compensatedWeight + pd);

        int rotorCount = Mathf.Max(1, rotors.Length);
        float perRotorForce = totalUpForce / rotorCount;

        for (int i = 0; i < rotors.Length; i++)
        {
            var r = rotors[i];
            if (r?.rotorTransform == null) continue;
            Vector3 liftDir = RotorLiftDirection(r.rotorTransform);
            rb.AddForceAtPosition(liftDir * perRotorForce, r.rotorTransform.position, ForceMode.Force);
        }

        float maxTotalPossible = maxRotorThrust * rotorCount;
        float targetNormalized = Mathf.Clamp01(totalUpForce / maxTotalPossible);
        currentThrottleNormalized = Mathf.MoveTowards(currentThrottleNormalized, targetNormalized, Time.fixedDeltaTime / Mathf.Max(0.0001f, throttleLag));
    }

    Vector3 RotorLiftDirection(Transform rotor)
    {
        Vector3 dir = rotor.forward;
        if (Vector3.Dot(dir, Vector3.up) < 0f) dir = -dir;
        return dir.normalized;
    }

    void ApplyTranslationalForces()
    {
        Vector3 moveDir = transform.forward * forwardInput + transform.right * strafeInput;
        
        Vector3 gpsCorrection = Vector3.zero;
        if (gps != null && gps.isJammingActive && gps.enableGPSSimulation)
        {
             gpsCorrection = gps.currentDrift * 8.0f;
        }

        Vector3 windForce = Vector3.zero;
        if (WeatherManager.Instance != null)
        {
            Vector3 windVector = WeatherManager.Instance.GetWindForce(transform.position);
            windForce = windVector * windResistance;
        }

        rb.AddForce((moveDir * translationalForce) + gpsCorrection + windForce, ForceMode.Force);
    }

    void ApplyActiveBraking()
    {
        if (!isAutonomousMode && !isPreciseMode && Mathf.Abs(forwardInput) < 0.1f && Mathf.Abs(strafeInput) < 0.1f)
        {
            Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
            rb.AddForce(-horizontalVelocity * activeBrakingPower, ForceMode.Acceleration);
        }
    }

    void ApplyYaw()
    {
        rb.AddTorque(Vector3.up * yawInput * yawPower, ForceMode.Force);
    }

    void ApplyTiltRealistic()
    {
        float targetPitch = forwardInput * maxTilt;
        float targetRoll = -strafeInput * maxTilt;

        if (Input.GetKey(KeyCode.C))
        {
            Vector3 localVelocity = transform.InverseTransformDirection(rb.linearVelocity);
            float horizontalSpeed = new Vector2(localVelocity.x, localVelocity.z).magnitude;

            if (horizontalSpeed > 1.0f)
            {
                float brakingPitch = Mathf.Clamp(-localVelocity.z * brakingTiltMultiplier, -maxTilt, maxTilt);
                float brakingRoll = Mathf.Clamp(localVelocity.x * brakingTiltMultiplier, -maxTilt, maxTilt);
                targetPitch += brakingPitch;
                targetRoll += brakingRoll;
            }
        }

        targetPitch = Mathf.Clamp(targetPitch, -maxTilt, maxTilt);
        targetRoll = Mathf.Clamp(targetRoll, -maxTilt, maxTilt);

        Quaternion targetRot = Quaternion.Euler(targetPitch, rb.rotation.eulerAngles.y, targetRoll);
        Quaternion smoothRot = Quaternion.Slerp(transform.rotation, targetRot, Time.fixedDeltaTime * tiltResponsiveness);
        rb.MoveRotation(smoothRot);
    }

    void ApplyPrecisionForces()
    {
        Vector3 targetVelocity = (transform.forward * forwardInput + transform.right * strafeInput) * 2.0f;
        Vector3 velocityError = targetVelocity - new Vector3(rb.linearVelocity.x, 0, rb.linearVelocity.z);
        rb.AddForce(velocityError * 5.0f, ForceMode.Acceleration);

        Quaternion targetRot = Quaternion.Euler(0, rb.rotation.eulerAngles.y, 0);
        Quaternion smoothRot = Quaternion.Slerp(transform.rotation, targetRot, Time.fixedDeltaTime * 5.0f);
        rb.MoveRotation(smoothRot);
    }

    void AnimateRotors()
    {
        float targetSpeed = motorsActive ? Mathf.Lerp(rotorIdleSpeed, rotorMaxSpeed, currentThrottleNormalized) : 0f;
        rotorAnimSpeed = Mathf.Lerp(rotorAnimSpeed, targetSpeed, Time.fixedDeltaTime * rotorSmooth);
        foreach (var r in rotors)
            if (r?.rotorAnimator?.runtimeAnimatorController != null)
                r.rotorAnimator.speed = rotorAnimSpeed;
    }

    void UpdateCamera()
    {
        if (!droneCamera) return;
        float targetYaw = rb.rotation.eulerAngles.y;
        cameraYaw = Mathf.LerpAngle(cameraYaw, targetYaw, Time.fixedDeltaTime * cameraSmooth);
        Vector3 rotatedOffset = Quaternion.Euler(cameraPitch, cameraYaw, 0f) * cameraOffset;
        Vector3 desiredPos = transform.position + rotatedOffset;
        droneCamera.position = Vector3.SmoothDamp(droneCamera.position, desiredPos, ref cameraVelocity, cameraLag);
        Quaternion lookRot = Quaternion.LookRotation(transform.position - droneCamera.position, Vector3.up);
        droneCamera.rotation = Quaternion.Slerp(droneCamera.rotation, lookRot, Time.fixedDeltaTime * cameraSmooth);
        droneCamera.GetComponent<Camera>().fieldOfView = cameraFOV;
    }

    void UpdateUI()
    {
        if (thrustSlider != null) thrustSlider.value = currentThrottleNormalized;
    }

    public float GetGroundY()
    {
        if (Physics.Raycast(transform.position, Vector3.down, out RaycastHit hit, 100f, groundCheckMask))
            return hit.point.y;
        return groundYAtStart;
    }

    public void SetAttachedMass(float mass) { attachedMass = mass; }
    public void ClearAttachedMass() { attachedMass = 0f; }
    public void SetPrecisionMode(bool isPrecise) { 
        isPreciseMode = isPrecise; 
        hoverKp = isPrecise ? originalHoverKp * 1.5f : originalHoverKp; 
    }
    
    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(new Vector3(transform.position.x, targetAltitudeWorld, transform.position.z), 0.15f);
    }
}