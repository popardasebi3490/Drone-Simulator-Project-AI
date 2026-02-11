using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

public class DroneAgentUniversal : Agent
{
    [Header("--- REFERINȚE SCENĂ ---")]
    public Transform target;       // Mingea reală
    public Transform dropZone;     // Zona de livrare
    public GameObject winScreen;   // UI-ul de victorie
    public DroneControllerAdvanced droneController; 
    public DroneSensor droneSensor; // Scriptul de senzori (se auto-detectează)

    [Header("--- CYBER SECURITY (ADVERSARIAL) ---")]
    public Transform ghostTargetViz; // TRAGE AICI SFERA 'GhostTarget'
    private bool isSpoofingActive = false; // Starea atacului

    [Header("--- SETĂRI ---")]
    public bool isShowcaseMode = true; 
    public float moveSpeed = 15f;      
    
    [Header("--- SETĂRI SPAWN ---")]
    public float spawnRange = 25f; // Hartă mare
    public float minDistance = 10f; // Distanța minimă de spawn

    // --- INTERNE ---
    private Rigidbody rb;
    private bool hasPackage = false;
    private bool missionComplete = false; 
    private Transform trainingArea;

    // Variabile restaurare fizică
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
        isSpoofingActive = false; // Resetăm atacul la rundă nouă
        
        if (winScreen != null) winScreen.SetActive(false);
        if (ghostTargetViz != null) ghostTargetViz.gameObject.SetActive(false);

        // Reset Fizică
        rb.isKinematic = false; 
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.rotation = Quaternion.identity;
        transform.localPosition = new Vector3(0, 2f, 0);

        // --- SPAWN DISTANȚAT ---
        
        // 1. Spawn Minge
        if (target != null)
        {
            if (trainingArea != null) target.SetParent(trainingArea);
            target.localPosition = GetRandomSpawnPos(Vector3.zero, minDistance);
        }

        // 2. Spawn DropZone
        if (dropZone != null)
        {
            Vector3 targetPos = (target != null) ? target.localPosition : Vector3.zero;
            dropZone.localPosition = GetRandomSpawnPos(targetPos, minDistance);
        }

        // 3. GhostTarget rămâne ascuns până la H
        if (ghostTargetViz != null)
        {
            ghostTargetViz.gameObject.SetActive(false);
        }
    }

    // Funcție pentru a găsi poziții libere departe de dronă
    Vector3 GetRandomSpawnPos(Vector3 avoidPos, float minDst)
    {
        Vector3 potentialPos = Vector3.zero;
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

        // --- VERIFICĂM DACĂ SENZORII VĂD FANTOMA ---
        Vector3 ghostLocation = Vector3.zero;
        bool ghostDetected = CheckForGhost(out ghostLocation);

        if (ghostDetected)
        {
            // ATAC REUȘIT! Senzorul e păcălit.
            if (trainingArea != null)
                perceivedDestination = trainingArea.InverseTransformPoint(ghostLocation);
            else
                perceivedDestination = ghostLocation;
        }

        Vector3 relativePos = perceivedDestination - transform.localPosition;

        sensor.AddObservation(relativePos.normalized);      
        sensor.AddObservation(relativePos.magnitude / 20f); 
        sensor.AddObservation(rb.linearVelocity);           
        sensor.AddObservation(hasPackage ? 1f : 0f);        
    }

    bool CheckForGhost(out Vector3 location)
    {
        location = Vector3.zero;
        if (droneSensor == null) return false;

        if (IsGhost(droneSensor.frontSensor)) { location = droneSensor.frontSensor.hitPoint; return true; }
        if (IsGhost(droneSensor.rightSensor)) { location = droneSensor.rightSensor.hitPoint; return true; }
        if (IsGhost(droneSensor.leftSensor))  { location = droneSensor.leftSensor.hitPoint; return true; }
        if (IsGhost(droneSensor.backSensor))  { location = droneSensor.backSensor.hitPoint; return true; }
        if (IsGhost(droneSensor.upSensor))    { location = droneSensor.upSensor.hitPoint; return true; }
        if (IsGhost(droneSensor.downSensor))  { location = droneSensor.downSensor.hitPoint; return true; }

        return false;
    }

    bool IsGhost(DroneSensor.SensorData data)
    {
        return data.isObstructed && data.tag == "GhostTarget";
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

        // --- VERIFICĂRI FIZICE REALE ---
        float distToTarget = Vector3.Distance(transform.localPosition, target.localPosition);
        float distToDrop = Vector3.Distance(transform.localPosition, dropZone.localPosition);
        float triggerDistance = 1.0f; 

        if (!hasPackage)
        {
            if (distToTarget < triggerDistance)
            {
                hasPackage = true;
                target.SetParent(transform);
                target.localPosition = new Vector3(0, -0.5f, 0); 
            }
        }
        else
        {
            if (distToDrop < triggerDistance)
            {
                Debug.Log("LIVRAT!");
                if (isShowcaseMode) Win(); else EndEpisode();
            }
        }
    }

    void Win()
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
        // --- 1. ACTIVARE ATAC INTELIGENTĂ (TASTA H) ---
        if (Input.GetKeyDown(KeyCode.H) && ghostTargetViz != null)
        {
            isSpoofingActive = !isSpoofingActive;
            
            if (isSpoofingActive)
            {
                // CÂND ACTIVĂM, TELEPORTĂM FANTOMA ÎN FAȚA DRONEI
                // Calculăm unde trebuie să meargă drona
                Vector3 currentGoal = hasPackage ? dropZone.localPosition : target.localPosition;
                
                // Calculăm direcția către țintă
                Vector3 directionToGoal = (currentGoal - transform.localPosition).normalized;

                // Plasăm fantoma la 7 metri în fața dronei, pe direcția țintei
                // Asta garantează că senzorul o va vedea și îi va bloca drumul
                Vector3 spawnPos = transform.localPosition + (directionToGoal * 7f);
                
                // Ne asigurăm că e la înălțimea corectă
                spawnPos.y = 2f; 

                ghostTargetViz.localPosition = spawnPos;
                ghostTargetViz.gameObject.SetActive(true);
                
                Debug.Log("⚠️ ATAC LANSAȚ! Fantoma interceptată pe traseu!");
            }
            else
            {
                // Dezactivare
                ghostTargetViz.gameObject.SetActive(false);
                Debug.Log("Atac Oprit.");
            }
        }

        // --- 2. RESTART (TASTA SPACE - doar la final) ---
        if (missionComplete && Input.GetKeyDown(KeyCode.Space))
        {
            EndEpisode(); 
        }
    }
}