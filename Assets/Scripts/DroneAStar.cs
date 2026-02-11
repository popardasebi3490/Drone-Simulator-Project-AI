using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class DroneAStar : MonoBehaviour
{
    [Header("Obiective")]
    public Transform target;
    public bool quitGameOnFinish = false;

    [Header("Parametri 'Pilot Precaut'")]
    [Range(0.1f, 1.0f)] public float maxSpeed = 0.3f; // 30% putere (Viteza mica!)
    public float rotationSpeed = 3.0f;
    public float brakeDistance = 3.0f; // Daca vede perete la 3m, incepe sa franeze

    [Header("Referinte Obligatorii")]
    public DroneControllerAdvanced droneController;
    public NavMeshAgent agent;
    public DroneSensor droneSensor; // Scriptul tau cu senzori!

    void Start()
    {
        // 1. Gasim componentele
        if (droneController == null) droneController = GetComponent<DroneControllerAdvanced>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (droneSensor == null) droneSensor = GetComponent<DroneSensor>();

        // 2. Configuram NavMesh-ul sa fie doar GPS
        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.updateUpAxis = false;

        // 3. Activam Controller-ul
        if (droneController != null)
        {
            droneController.isAutonomousMode = true;
            droneController.motorsActive = true;
        }
    }

    void Update()
    {
        if (target == null) return;

        // --- 1. VERIFICARE FINAL ---
        if (Vector3.Distance(transform.position, target.position) < 1.5f)
        {
            Debug.Log("Victorie!");
            if (quitGameOnFinish) Application.Quit();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        // --- 2. UPDATE GPS ---
        agent.SetDestination(target.position);
        agent.nextPosition = transform.position;

        // Calculam directia spre urmatorul punct A*
        Vector3 nextPoint = agent.steeringTarget;
        Vector3 dirGlobal = (nextPoint - transform.position).normalized;
        Vector3 dirLocal = transform.InverseTransformDirection(dirGlobal);

        // --- 3. DECIZII PE BAZA SENZORILOR ---
        
        // Citim datele din scriptul tau DroneSensor
        bool obstacleFront = droneSensor.frontSensor.isObstructed;
        float distFront = droneSensor.frontSensor.distance;

        // A. ROTATIA (Mereu ne rotim spre tinta A*)
        droneController.yawInput = dirLocal.x * rotationSpeed;

        // B. MISCAREA (Cu Frana de urgenta)
        float forwardCmd = 0f;

        if (obstacleFront && distFront < brakeDistance)
        {
            // CAZ CRITIC: Avem perete in fata!
            if (distFront < 1.0f)
            {
                // Prea aproape! Dam putin inapoi sau stam pe loc
                forwardCmd = -0.1f; 
            }
            else
            {
                // Ne apropiem de perete, incetinim drastic
                forwardCmd = 0.05f; // Viteza de furnica
            }
            
            // Daca A* zice sa mergem in fata, dar e perete, il ignoram si ne rotim mai tare
            // Asta ajuta drona sa se desprinda de perete
             if (Mathf.Abs(dirLocal.x) > 0.1f) 
             {
                 forwardCmd = 0f; // Oprim motoarele fata, lasam doar rotatia
             }
        }
        else
        {
            // CAZ LIBER: Nu e perete aproape
            
            // Logica "Turn then Move": Daca trebuie sa cotim mult, nu acceleram
            if (Mathf.Abs(dirLocal.x) > 0.3f)
            {
                forwardCmd = 0.0f; // Ne rotim pe loc
            }
            else
            {
                forwardCmd = maxSpeed; // Mergem in fata
            }
        }

        // --- 4. APLICARE COMENZI ---
        droneController.forwardInput = forwardCmd;
        
        // Strafe mic ca sa ajute la centrarea pe culoar
        droneController.strafeInput = dirLocal.x * 0.2f; 
        
        // Mentinem Altitudinea
        droneController.targetAltitudeWorld = 2.0f;
    }
}