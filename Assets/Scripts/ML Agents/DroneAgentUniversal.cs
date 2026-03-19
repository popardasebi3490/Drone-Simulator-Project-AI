using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class DroneAgentUniversal : Agent
{
    [Header("Scene References")]
    public Transform target;       
    public Transform dropZone;     
    public GameObject winScreen;   
    public DroneControllerAdvanced droneController; 
    public DroneSensor droneSensor; 

    [Header("Cybersecurity (Adversarial)")]
    public Transform ghostTargetViz; 
    private bool isSpoofingActive = false; 

    [Header("Settings")]
    public bool isShowcaseMode = true; 
    public float moveSpeed = 15f;      
    
    [Header("Spawn Settings")]
    public float spawnRange = 25f; 
    public float minDistance = 10f; 

    private Rigidbody rb;
    private bool hasPackage = false;
    private bool missionComplete = false; 
    private Transform trainingArea;

    private float originalDrag;
    private float originalAngularDrag;
    private bool originalUseGravity;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        trainingArea = transform.parent;
        if (droneSensor == null) droneSensor = GetComponent<DroneSensor>();

        originalDrag = rb.linearDamping;
        originalAngularDrag = rb.angularDamping;
        originalUseGravity = rb.useGravity;

        if (!isShowcaseMode)
        {
            rb.useGravity = false;
            rb.linearDamping = 10f;
            rb.angularDamping = 10f;
        }

        if (winScreen != null) winScreen.SetActive(false);
        if (ghostTargetViz != null) ghostTargetViz.gameObject.SetActive(false);
    }

    public override void OnEpisodeBegin()
    {
        missionComplete = false;
        hasPackage = false;
        isSpoofingActive = false; 
        
        if (winScreen != null) winScreen.SetActive(false);
        if (ghostTargetViz != null) ghostTargetViz.gameObject.SetActive(false);

        rb.isKinematic = false; 
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.rotation = Quaternion.identity;
        transform.localPosition = new Vector3(0, 2f, 0);

        if (target != null)
        {
            if (trainingArea != null) target.SetParent(trainingArea);
            target.localPosition = GetRandomSpawnPos(Vector3.zero, minDistance);
        }

        if (dropZone != null)
        {
            Vector3 targetPos = (target != null) ? target.localPosition : Vector3.zero;
            dropZone.localPosition = GetRandomSpawnPos(targetPos, minDistance);
        }
    }

    private Vector3 GetRandomSpawnPos(Vector3 avoidPos, float minDst)
    {
        Vector3 potentialPos;
        int safetyCheck = 0;
        do 
        {
            potentialPos = new Vector3(Random.Range(-spawnRange, spawnRange), 2f, Random.Range(-spawnRange, spawnRange));
            safetyCheck++;
        } 
        while (Vector3.Distance(potentialPos, avoidPos) < minDst && safetyCheck < 20);

        return potentialPos;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        if (missionComplete)
        {
            sensor.AddObservation(Vector3.zero);
            sensor.AddObservation(0f);
            sensor.AddObservation(Vector3.zero);
            sensor.AddObservation(0f);
            return;
        }

        Vector3 realDestination = hasPackage ? dropZone.localPosition : target.localPosition;
        Vector3 perceivedDestination = realDestination; 

        if (CheckForGhost(out Vector3 ghostLocation))
        {
            perceivedDestination = trainingArea != null ? trainingArea.InverseTransformPoint(ghostLocation) : ghostLocation;
        }

        Vector3 relativePos = perceivedDestination - transform.localPosition;

        sensor.AddObservation(relativePos.normalized);      
        sensor.AddObservation(relativePos.magnitude / 20f); 
        sensor.AddObservation(rb.linearVelocity);           
        sensor.AddObservation(hasPackage ? 1f : 0f);        
    }

    private bool CheckForGhost(out Vector3 location)
    {
        location = Vector3.zero;
        if (droneSensor == null) return false;

        DroneSensor.SensorData[] sensors = { 
            droneSensor.frontSensor, droneSensor.rightSensor, droneSensor.leftSensor, 
            droneSensor.backSensor, droneSensor.upSensor, droneSensor.downSensor 
        };

        foreach (var sensor in sensors)
        {
            if (sensor.isObstructed && sensor.tag == "GhostTarget")
            {
                location = sensor.hitPoint;
                return true;
            }
        }
        return false;
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        if (missionComplete) return;

        float moveX = actions.ContinuousActions[0];
        float moveY = actions.ContinuousActions[1];
        float moveZ = actions.ContinuousActions[2];
        float rotateY = actions.ContinuousActions[3];

        Vector3 movement = (transform.forward * moveZ) + (transform.right * moveX) + (transform.up * moveY);
        rb.AddForce(movement * moveSpeed * 5f);
        transform.Rotate(Vector3.up * rotateY * 200f * Time.fixedDeltaTime);

        CheckMissionProgress();
    }

    private void CheckMissionProgress()
    {
        float distToTarget = Vector3.Distance(transform.localPosition, target.localPosition);
        float distToDrop = Vector3.Distance(transform.localPosition, dropZone.localPosition);
        float triggerDistance = 1.0f; 

        if (!hasPackage && distToTarget < triggerDistance)
        {
            hasPackage = true;
            target.SetParent(transform);
            target.localPosition = new Vector3(0, -0.5f, 0); 
        }
        else if (hasPackage && distToDrop < triggerDistance)
        {
            if (isShowcaseMode) Win(); else EndEpisode();
        }
    }

    private void Win()
    {
        missionComplete = true; 
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true; 
        if (winScreen != null) winScreen.SetActive(true);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var actions = actionsOut.ContinuousActions;
        actions[0] = Input.GetAxis("Horizontal");
        actions[1] = Input.GetKey(KeyCode.Space) ? 1f : (Input.GetKey(KeyCode.C) ? -1f : 0f);
        actions[2] = Input.GetAxis("Vertical");
        actions[3] = Input.GetAxis("Mouse X");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.H) && ghostTargetViz != null)
        {
            isSpoofingActive = !isSpoofingActive;
            
            if (isSpoofingActive)
            {
                Vector3 currentGoal = hasPackage ? dropZone.localPosition : target.localPosition;
                Vector3 directionToGoal = (currentGoal - transform.localPosition).normalized;
                Vector3 spawnPos = transform.localPosition + (directionToGoal * 7f);
                spawnPos.y = 2f; 

                ghostTargetViz.localPosition = spawnPos;
                ghostTargetViz.gameObject.SetActive(true);
            }
            else
            {
                ghostTargetViz.gameObject.SetActive(false);
            }
        }

        if (missionComplete && Input.GetKeyDown(KeyCode.Space))
        {
            EndEpisode(); 
        }
    }
}