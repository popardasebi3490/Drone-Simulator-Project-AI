using UnityEngine;

public class DroneGrabber : MonoBehaviour
{
    [Header("Configuration")]
    public string targetTag = "PickupItem";
    
    [Header("State (Read Only)")]
    public Rigidbody objectInRange; 
    public Rigidbody heldObject;    
    
    private FixedJoint joint;
    private DroneControllerAdvanced controller;
    private Collider[] droneColliders;

    void Start()
    {
        controller = GetComponentInParent<DroneControllerAdvanced>();
        if (controller != null)
            droneColliders = controller.GetComponentsInChildren<Collider>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(targetTag))
            objectInRange = other.attachedRigidbody;
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(targetTag) && other.attachedRigidbody == objectInRange)
            objectInRange = null;
    }

    public bool TryGrab()
    {
        if (objectInRange == null || heldObject != null) return false;

        heldObject = objectInRange;
        
        if (droneColliders != null)
        {
            Collider packageCol = heldObject.GetComponent<Collider>();
            foreach (var droneCol in droneColliders)
                Physics.IgnoreCollision(droneCol, packageCol, true);
        }

        heldObject.transform.position = transform.position;
        heldObject.transform.rotation = transform.rotation;

        joint = gameObject.AddComponent<FixedJoint>();
        joint.connectedBody = heldObject;
        joint.breakForce = Mathf.Infinity;

        if (controller != null) controller.SetAttachedMass(heldObject.mass);

        return true;
    }

    public void Release()
    {
        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        if (heldObject != null)
        {
            if (droneColliders != null)
            {
                Collider packageCol = heldObject.GetComponent<Collider>();
                foreach (var droneCol in droneColliders)
                    Physics.IgnoreCollision(droneCol, packageCol, false);
            }
            heldObject = null;
        }

        if (controller != null) controller.ClearAttachedMass();
    }

    public bool IsTouchingPackage()
    {
        return objectInRange != null;
    }
}