using UnityEngine;
using UnityEngine.SceneManagement;

public class DroneAStar : MonoBehaviour
{
    [Header("Objectives")]
    public Transform target;
    public bool quitGameOnFinish = false;

    [Header("Flight Parameters")]
    [Range(0.1f, 2.0f)] public float maxSpeed = 1.0f; 
    public float rotationSpeed = 3.0f;
    public float targetAltitude = 2.0f;

    [Header("Required References")]
    public DroneControllerAdvanced droneController;

    void Start()
    {
        if (droneController == null) 
            droneController = GetComponent<DroneControllerAdvanced>();

        if (droneController != null)
        {
            droneController.isAutonomousMode = true;
            droneController.motorsActive = true;
        }
    }

    void Update()
    {
        if (target == null) return;

        Vector2 dronePos2D = new Vector2(transform.position.x, transform.position.z);
        Vector2 targetPos2D = new Vector2(target.position.x, target.position.z);

        if (Vector2.Distance(dronePos2D, targetPos2D) < 2.0f)
        {
            Debug.Log("[Simple Navigation] Destination reached successfully!");
            
            if (droneController != null)
            {
                droneController.forwardInput = 0;
                droneController.yawInput = 0;
                droneController.strafeInput = 0;
            }

            if (quitGameOnFinish) 
            {
                #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
                #else
                    Application.Quit();
                #endif
            }
            else 
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
            return;
        }

        Vector3 directionToTarget = (target.position - transform.position).normalized;
        Vector3 localDirection = transform.InverseTransformDirection(directionToTarget);

        if (droneController != null)
        {
            droneController.yawInput = localDirection.x * rotationSpeed;

            float forwardCmd = 0f;
            
            if (Mathf.Abs(localDirection.x) > 0.3f)
            {
                forwardCmd = maxSpeed * 0.3f; 
            }
            else
            {
                forwardCmd = maxSpeed; 
            }

            droneController.forwardInput = forwardCmd;
            droneController.strafeInput = localDirection.x * 0.2f; 
            
            droneController.targetAltitudeWorld = targetAltitude;
        }
    }
}