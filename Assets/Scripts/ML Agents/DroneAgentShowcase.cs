using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class DroneAgentShowcase : Agent
{
    [Header("References")]
    public Transform target;       
    public Transform dropZone;     
    public DroneControllerAdvanced droneController; 
    public GameObject winScreen; 

    [Header("Cybersecurity (Toggle: H)")]
    public bool isUnderAttack = false; 
    public Vector3 attackOffset = new Vector3(4f, 0f, 4f); 
    public Transform ghostTargetViz;   

    [Header("Tuning Parameters")]
    private float aiMoveForce = 12f;    
    private float aiRotationForce = 2f; 

    private bool hasPackage = false;
    private Rigidbody rb;
    private bool missionComplete = false;
    private Transform initialParent;
    
    private float defaultDrag;
    private float defaultAngularDrag;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        initialParent = transform.parent;
        MaxStep = 0; 

        defaultDrag = rb.linearDamping;
        defaultAngularDrag = rb.angularDamping;

        rb.linearDamping = 1.0f;
        rb.angularDamping = 5.0f; 

        if (droneController == null) droneController = GetComponent<DroneControllerAdvanced>();
        if (droneController != null)
        {
            droneController.isAutonomousMode = true;
            droneController.motorsActive = true; 
        }

        if (ghostTargetViz != null) ghostTargetViz.gameObject.SetActive(false);
        if (winScreen != null) winScreen.SetActive(false);
    }

    protected override void OnDisable()
    {
        base.OnDisable(); 

        if (rb != null)
        {
            rb.linearDamping = defaultDrag;
            rb.angularDamping = defaultAngularDrag;
        }
    }

    public override void OnEpisodeBegin()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        hasPackage = false;
        missionComplete = false;

        if (target != null)
        {
            target.SetParent(initialParent);
            Rigidbody targetRb = target.GetComponent<Rigidbody>();
            if (targetRb) 
            {
                targetRb.isKinematic = true; 
                targetRb.linearVelocity = Vector3.zero;
                targetRb.angularVelocity = Vector3.zero;
            }
            if (target.GetComponent<Collider>()) target.GetComponent<Collider>().enabled = true;
        }

        if (droneController != null) droneController.targetAltitudeWorld = 2.0f;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        if (missionComplete) return;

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
        else if (ghostTargetViz != null && ghostTargetViz.gameObject.activeSelf) 
        {
            ghostTargetViz.gameObject.SetActive(false);
        }

        sensor.AddObservation(transform.localPosition);
        sensor.AddObservation(rb.linearVelocity);
        sensor.AddObservation(rb.angularVelocity);
        sensor.AddObservation(transform.up);
        sensor.AddObservation(hasPackage ? perceivedDrop : perceivedTarget);
    }

    public override void OnActionReceived(ActionBuffers actionBuffers)
    {
        if (missionComplete) return;

        var actions = actionBuffers.ContinuousActions;
        float throttle = (actions[3] + 1f) * 0.5f; 
        Vector3 moveDir = transform.forward * actions[0] + transform.right * actions[1];
        
        rb.AddForce(moveDir * aiMoveForce);
        rb.AddForce(transform.up * throttle * aiMoveForce);
        rb.AddRelativeTorque(new Vector3(0, actions[2], 0) * aiRotationForce);

        if (droneController != null)
        {
            if (actions[3] > 0.1f) droneController.targetAltitudeWorld += 0.05f;
            if (actions[3] < -0.1f) droneController.targetAltitudeWorld -= 0.05f;
            droneController.targetAltitudeWorld = Mathf.Clamp(droneController.targetAltitudeWorld, 1.0f, 8f);
        }

        HandleMissionLogic();
        CheckBounds();
    }

    private void HandleMissionLogic()
    {
        float distToTarget = Vector3.Distance(transform.localPosition, target.localPosition);
        float distToZone = Vector3.Distance(transform.localPosition, dropZone.localPosition);

        if (!hasPackage && distToTarget < 1.5f)
        {
            hasPackage = true;
            target.SetParent(transform); 
            target.localPosition = new Vector3(0, -0.8f, 0); 
            target.localRotation = Quaternion.identity;

            Rigidbody targetRb = target.GetComponent<Rigidbody>();
            if (targetRb) targetRb.isKinematic = true; 
            if (target.GetComponent<Collider>()) target.GetComponent<Collider>().enabled = false;
        }
        else if (hasPackage && distToZone < 1.5f)
        {
            FinishMission();
        }
    }

    private void CheckBounds()
    {
        if (transform.localPosition.y < -10f)
        {
            transform.localPosition = new Vector3(0, 5f, 0);
            rb.linearVelocity = Vector3.zero;
        }
    }

    private void FinishMission()
    {
        missionComplete = true;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true; 

        target.SetParent(initialParent); 
        
        Rigidbody targetRb = target.GetComponent<Rigidbody>();
        if (targetRb) targetRb.isKinematic = false; 
        if (target.GetComponent<Collider>()) target.GetComponent<Collider>().enabled = true;

        if (winScreen != null) winScreen.SetActive(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H)) isUnderAttack = !isUnderAttack;
    }
}