using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class DroneAStar : MonoBehaviour
{
    [Header("Objectives")]
    public Transform target;
    public bool quitGameOnFinish = false;

    [Header("Cautious Pilot Parameters")]
    [Range(0.1f, 1.0f)] public float maxSpeed = 0.3f; 
    public float rotationSpeed = 3.0f;
    public float brakeDistance = 3.0f; 

    [Header("Required References")]
    public DroneControllerAdvanced droneController;
    public NavMeshAgent agent;
    public DroneSensor droneSensor; 

    void Start()
    {
        if (droneController == null) droneController = GetComponent<DroneControllerAdvanced>();
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (droneSensor == null) droneSensor = GetComponent<DroneSensor>();

        agent.updatePosition = false;
        agent.updateRotation = false;
        agent.updateUpAxis = false;

        if (droneController != null)
        {
            droneController.isAutonomousMode = true;
            droneController.motorsActive = true;
        }
    }

    void Update()
    {
        if (target == null) return;

        if (Vector3.Distance(transform.position, target.position) < 1.5f)
        {
            if (quitGameOnFinish) Application.Quit();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            return;
        }

        agent.SetDestination(target.position);
        agent.nextPosition = transform.position;

        Vector3 nextPoint = agent.steeringTarget;
        Vector3 dirGlobal = (nextPoint - transform.position).normalized;
        Vector3 dirLocal = transform.InverseTransformDirection(dirGlobal);

        bool obstacleFront = droneSensor.frontSensor.isObstructed;
        float distFront = droneSensor.frontSensor.distance;

        droneController.yawInput = dirLocal.x * rotationSpeed;

        float forwardCmd = 0f;

        if (obstacleFront && distFront < brakeDistance)
        {
            if (distFront < 1.0f)
                forwardCmd = -0.1f; 
            else
                forwardCmd = 0.05f; 
            
             if (Mathf.Abs(dirLocal.x) > 0.1f) 
                 forwardCmd = 0f; 
        }
        else
        {
            if (Mathf.Abs(dirLocal.x) > 0.3f)
                forwardCmd = 0.0f; 
            else
                forwardCmd = maxSpeed; 
        }

        droneController.forwardInput = forwardCmd;
        droneController.strafeInput = dirLocal.x * 0.2f; 
        droneController.targetAltitudeWorld = 2.0f;
    }
}