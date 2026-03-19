using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using System.Collections;

public class DroneAStarSmart : MonoBehaviour
{
    [Header("Objectives")]
    public Transform target;
    public bool quitGameOnFinish = false;

    [Header("Visualization")]
    public LineRenderer pathLine; 
    public float startDelay = 3.0f; 

    [Header("Flight Parameters")]
    public float flyAltitude = 1.2f;  
    public float ceilingLimit = 2.5f; 
    public float maxSpeed = 4.0f; 
    public float rotationSpeed = 5.0f; 
    public float brakeDistance = 2.0f; 

    [Header("References")]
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

    private IEnumerator ShowPathAndStart()
    {
        NavMeshPath path = new NavMeshPath();
        agent.CalculatePath(target.position, path);

        if (path.status == NavMeshPathStatus.PathComplete && pathLine != null)
        {
            pathLine.positionCount = path.corners.Length;
            for (int i = 0; i < path.corners.Length; i++)
            {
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

        bool obstacleFront = droneSensor != null && droneSensor.frontSensor.isObstructed;
        float distFront = droneSensor != null ? droneSensor.frontSensor.distance : 999f;

        if (droneController != null)
        {
            droneController.yawInput = dirLocal.x * rotationSpeed;
            float forwardCmd = 0f;

            if (obstacleFront && distFront < brakeDistance)
            {
                forwardCmd = (distFront < 1.0f) ? -1.0f : 0.2f;
                if (Mathf.Abs(dirLocal.x) > 0.1f) forwardCmd = 0f;
            }
            else
            {
                forwardCmd = (Mathf.Abs(dirLocal.x) > 0.4f) ? maxSpeed * 0.4f : maxSpeed;
            }

            droneController.forwardInput = forwardCmd;
            droneController.strafeInput = dirLocal.x * 0.8f; 

            droneController.targetAltitudeWorld = (transform.position.y > ceilingLimit) ? 0.5f : flyAltitude;
        }
    }
}