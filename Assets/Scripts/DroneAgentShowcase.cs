using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class DroneAgentShowcase : Agent
{
    [Header("---- REFERINTE ----")]
    public Transform target;       
    public Transform dropZone;     
    public DroneControllerAdvanced droneController; 
    public GameObject winScreen; 

    [Header("---- CYBERSECURITY (Tasta H) ----")]
    public bool isUnderAttack = false; 
    public Vector3 attackOffset = new Vector3(4f, 0f, 4f); 
    public Transform ghostTargetViz;   

    [Header("---- PARAMETRI CALIBRATI ----")]
    // Forta mica = Control bun
    private float aiMoveForce = 12f;    
    private float aiRotationForce = 2f; 

    // State
    private bool hasPackage = false;
    private Rigidbody rBody;
    private bool missionComplete = false;
    private Transform initialParent;
    
    // Valori originale pentru restaurare
    private float defaultDrag;
    private float defaultAngularDrag;

    public override void Initialize()
    {
        rBody = GetComponent<Rigidbody>();
        initialParent = transform.parent;
        MaxStep = 0; // Infinit

        // 1. SALVAM SETARILE ORIGINALE
        defaultDrag = rBody.linearDamping;
        defaultAngularDrag = rBody.angularDamping;

        // 2. FORTAM STABILITATEA PENTRU AI
        // Drag 1.0 = Nu aluneca
        // Angular Drag 5.0 = NU SE INVARTE NECONTROLAT (Asta e fixul pentru rotire)
        rBody.linearDamping = 1.0f;
        rBody.angularDamping = 5.0f; 

        if (droneController == null) droneController = GetComponent<DroneControllerAdvanced>();
        if (droneController != null)
        {
            droneController.isAutonomousMode = true;
            droneController.motorsActive = true; // Le pornim noi din cod
        }

        if (ghostTargetViz != null) ghostTargetViz.gameObject.SetActive(false);
        if (winScreen != null) winScreen.SetActive(false);
    }

    void OnDisable()
    {
        // Punem setarile inapoi cand iesim din scena
        if (rBody != null)
        {
            rBody.linearDamping = defaultDrag;
            rBody.angularDamping = defaultAngularDrag;
        }
    }

    public override void OnEpisodeBegin()
    {
        rBody.linearVelocity = Vector3.zero;
        rBody.angularVelocity = Vector3.zero;
        hasPackage = false;
        missionComplete = false;

        // Reset Tinta
        if (target != null)
        {
            target.SetParent(initialParent);
            Rigidbody targetRb = target.GetComponent<Rigidbody>();
            if(targetRb) 
            {
                targetRb.isKinematic = true; // O tinem fixa pana incepe
                targetRb.linearVelocity = Vector3.zero;
                targetRb.angularVelocity = Vector3.zero;
            }
            
            // Reactivam coliziunea
            if(target.GetComponent<Collider>()) target.GetComponent<Collider>().enabled = true;
        }

        if (droneController != null) droneController.targetAltitudeWorld = 2.0f;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        if (missionComplete) return;

        // CYBER LOGIC
        Vector3 perceivedTarget = target.localPosition;
        Vector3 perceivedDrop = dropZone.localPosition;

        if (isUnderAttack)
        {
            perceivedTarget += attackOffset;
            perceivedDrop += attackOffset;
            
            if (ghostTargetViz != null) 
            {
                if (!ghostTargetViz.gameObject.activeSelf) ghostTargetViz.gameObject.SetActive(true);
                Vector3 dest = hasPackage ? perceivedDrop : perceivedTarget;
                ghostTargetViz.position = initialParent != null ? initialParent.TransformPoint(dest) : dest;
            }
        }
        else
        {
            if (ghostTargetViz != null && ghostTargetViz.gameObject.activeSelf) 
                ghostTargetViz.gameObject.SetActive(false);
        }

        // OBSERVATII (FIX 15)
        sensor.AddObservation(transform.localPosition);
        sensor.AddObservation(rBody.linearVelocity);
        sensor.AddObservation(rBody.angularVelocity);
        sensor.AddObservation(transform.up);

        if (!hasPackage) sensor.AddObservation(perceivedTarget);
        else sensor.AddObservation(perceivedDrop);
    }

    public override void OnActionReceived(ActionBuffers actionBuffers)
    {
        if (missionComplete) return;

        var actions = actionBuffers.ContinuousActions;

        // MISCARE
        float throttle = (actions[3] + 1f) * 0.5f; 
        Vector3 moveDir = transform.forward * actions[0] + transform.right * actions[1];
        
        rBody.AddForce(moveDir * aiMoveForce);
        rBody.AddForce(transform.up * throttle * aiMoveForce);
        rBody.AddRelativeTorque(new Vector3(0, actions[2], 0) * aiRotationForce);

        // ALTITUDINE
        if (droneController != null)
        {
            if (actions[3] > 0.1f) droneController.targetAltitudeWorld += 0.05f;
            if (actions[3] < -0.1f) droneController.targetAltitudeWorld -= 0.05f;
            droneController.targetAltitudeWorld = Mathf.Clamp(droneController.targetAltitudeWorld, 1.0f, 8f);
        }

        // LOGICA PICKUP / DROP
        float distToTarget = Vector3.Distance(transform.localPosition, target.localPosition);
        float distToZone = Vector3.Distance(transform.localPosition, dropZone.localPosition);

        if (!hasPackage)
        {
            // --- PICK UP ---
            if (distToTarget < 1.5f)
            {
                hasPackage = true;
                target.SetParent(transform); 
                
                // Pozitionare sub drona (-0.8 metri)
                target.localPosition = new Vector3(0, -0.8f, 0); 
                target.localRotation = Quaternion.identity;

                // --- FIX FINAL: OPRIM FIZICA MINGII ---
                // Asta opreste "invartitul" cauzat de greutatea mingii
                Rigidbody targetRb = target.GetComponent<Rigidbody>();
                if(targetRb) targetRb.isKinematic = true; 

                // Oprim coliziunea sa nu se loveasca de picioarele dronei
                if(target.GetComponent<Collider>()) target.GetComponent<Collider>().enabled = false;
            }
        }
        else
        {
            // --- DROP OFF ---
            if (distToZone < 1.5f)
            {
                FinishMission();
            }
        }

        // Siguranta
        if (transform.localPosition.y < -10f)
        {
            transform.localPosition = new Vector3(0, 5f, 0);
            rBody.linearVelocity = Vector3.zero;
        }
    }

    void FinishMission()
    {
        missionComplete = true;
        rBody.linearVelocity = Vector3.zero;
        rBody.angularVelocity = Vector3.zero;
        rBody.isKinematic = true; 

        target.SetParent(initialParent); 
        
        // Reactivam fizica la final ca sa cada frumos pe jos
        Rigidbody targetRb = target.GetComponent<Rigidbody>();
        if(targetRb) targetRb.isKinematic = false; 

        if(target.GetComponent<Collider>()) target.GetComponent<Collider>().enabled = true;

        if (winScreen != null) winScreen.SetActive(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H)) isUnderAttack = !isUnderAttack;
    }
}