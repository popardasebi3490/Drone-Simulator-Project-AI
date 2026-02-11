using UnityEngine;

/// <summary>
/// DroneController controls a basic quadcopter-like movement using Unity's physics engine.
/// It applies lift (thrust) to fight gravity, adds directional forces for movement,
/// and torque for yaw rotation. Designed for manual or semi-autonomous control.
/// </summary>

public class DroneController : MonoBehaviour
{
    [SerializeField] public float thrust = 1.5f;
    [SerializeField] public float speed = 5f;
    [SerializeField] public float rotationSpeed = 50f;

    public Rigidbody rb;

    void Awake()
    {
        thrust *= 9.81f;
    }

    void FixedUpdate()
    {
        // Lift control
        float lift = Input.GetKey(KeyCode.Space) ? thrust : (Input.GetKey(KeyCode.C) ? -thrust : 0);
        rb.AddForce(Vector3.up * lift);

        // Forward/Backward and strafe movement
        float moveX = Input.GetAxis("Horizontal") * speed;
        float moveZ = Input.GetAxis("Vertical") * speed;
        Vector3 move = transform.right * moveX + transform.forward * moveZ;
        rb.AddForce(move);

        // Yaw rotation
        if (Input.GetKey(KeyCode.Q)) rb.AddTorque(Vector3.up * -rotationSpeed);
        if (Input.GetKey(KeyCode.E)) rb.AddTorque(Vector3.up * rotationSpeed);

        // Self-leveling (stabilization)
        Quaternion desiredRotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
        Quaternion currentRotation = transform.rotation;
        Quaternion delta = desiredRotation * Quaternion.Inverse(currentRotation);
        delta.ToAngleAxis(out float angle, out Vector3 axis);
        rb.AddTorque(axis * angle * 0.1f);
    }
}
