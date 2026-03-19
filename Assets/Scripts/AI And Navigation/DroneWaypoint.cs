using UnityEngine;

public class DroneWaypoint : MonoBehaviour
{
    [Header("Navigation Settings")]
    public Transform target;
    public float arrivalThreshold = 2f;
    public float moveForce = 10f;

    private Rigidbody rb;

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