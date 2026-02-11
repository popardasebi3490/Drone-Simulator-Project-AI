using UnityEngine;

/// <summary>
/// Simple waypoint follower for the drone.
/// Moves the drone towards a target position using physics forces.
/// </summary>

public class DroneWaypoint : MonoBehaviour
{
    public Transform target;
    public float arrivalThreshold = 2f;
    public float moveForce = 10f;

    private Rigidbody rb;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void FixedUpdate()
    {
        if (target == null) return;

        Vector3 direction = (target.position - transform.position).normalized;

        rb.AddForce(direction * moveForce);

        Quaternion lookRot = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.fixedDeltaTime);
    }
}
