using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.Collections;

public class DroneAStarSmart : MonoBehaviour
{
    [Header("Obiective")]
    public Transform target;
    public bool quitGameOnFinish = false;

    [Header("Vizualizare (Showcase)")]
    public LineRenderer pathLine; 
    public float startDelay = 3.0f; 

    [Header("Parametri Zbor")]
    public float flyAltitude = 1.2f;  // Inaltimea ideala (mai joasa)
    public float ceilingLimit = 2.5f; // Daca trece de asta, o trintim jos
    
    // Viteza mare ca sa compensam "PrecisionMode"
    public float maxSpeed = 4.0f; 
    public float rotationSpeed = 5.0f; 
    public float brakeDistance = 2.0f; 

    [Header("Referinte")]
    public DroneControllerAdvanced droneController;
    public NavMeshAgent agent;
    public DroneSensor droneSensor;

    private bool isFlying = false;

    void Start()
    {
        if (droneController == null) droneController = GetComponent<DroneControllerAdvanced>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (droneSensor == null) droneSensor = GetComponent<DroneSensor>();
        if (pathLine == null) pathLine = GetComponent<LineRenderer>();

        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.updateUpAxis = false;

        if (droneController != null)
        {
            droneController.isAutonomousMode = true;
            droneController.SetPrecisionMode(true); 
            droneController.motorsActive = false;
            droneController.forwardInput = 0;
        }

        StartCoroutine(ShowPathAndStart());
    }

    IEnumerator ShowPathAndStart()
    {
        NavMeshPath path = new NavMeshPath();
        agent.CalculatePath(target.position, path);

        if (path.status == NavMeshPathStatus.PathComplete)
        {
            pathLine.positionCount = path.corners.Length;
            for (int i = 0; i < path.corners.Length; i++)
            {
                // Desenam linia putin deasupra podelei
                pathLine.SetPosition(i, path.corners[i] + Vector3.up * 0.5f);
            }
        }

        yield return new WaitForSeconds(startDelay);

        isFlying = true;
        if (droneController != null) droneController.motorsActive = true;
    }

    void Update()
    {
        if (!isFlying || target == null) return;

        // --- FINAL ---
        if (Vector3.Distance(transform.position, target.position) < 1.5f)
        {
            if (quitGameOnFinish) Application.Quit();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        // --- GPS ---
        agent.SetDestination(target.position);
        agent.nextPosition = transform.position;

        Vector3 nextPoint = agent.steeringTarget;
        Vector3 dirGlobal = (nextPoint - transform.position).normalized;
        Vector3 dirLocal = transform.InverseTransformDirection(dirGlobal);

        // --- SENZORI ---
        bool obstacleFront = droneSensor != null && droneSensor.frontSensor.isObstructed;
        float distFront = droneSensor != null ? droneSensor.frontSensor.distance : 999f;

        // --- CONTROL ---
        if (droneController != null)
        {
            droneController.yawInput = dirLocal.x * rotationSpeed;

            float forwardCmd = 0f;

            // Logica Evitare
            if (obstacleFront && distFront < brakeDistance)
            {
                if (distFront < 1.0f) forwardCmd = -1.0f; // Marsarier puternic
                else forwardCmd = 0.2f; 
                
                if (Mathf.Abs(dirLocal.x) > 0.1f) forwardCmd = 0f;
            }
            else
            {
                // Logica Viteza
                if (Mathf.Abs(dirLocal.x) > 0.4f) 
                    forwardCmd = maxSpeed * 0.4f; 
                else 
                    forwardCmd = maxSpeed;
            }

            droneController.forwardInput = forwardCmd;
            droneController.strafeInput = dirLocal.x * 0.8f; 

            // --- SISTEM ANTI-CLIMB & ALTITUDINE ---
            
            // Verificam daca drona a sarit gardul (e prea sus)
            if (transform.position.y > ceilingLimit)
            {
                // FORTAM COBORAREA: Setam tinta sub pamant temporar ca sa coboare rapid
                droneController.targetAltitudeWorld = 0.5f; 
            }
            else
            {
                // Zbor normal
                droneController.targetAltitudeWorld = flyAltitude;
            }
        }
    }
}