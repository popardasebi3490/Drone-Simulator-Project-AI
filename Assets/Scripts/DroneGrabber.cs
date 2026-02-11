using UnityEngine;

public class DroneGrabber : MonoBehaviour
{
    [Header("Configurare")]
    public string targetTag = "PickupItem";
    
    // Starea internă
    public Rigidbody objectInRange; // Pachetul pe care îl atingem
    public Rigidbody heldObject;    // Pachetul pe care îl cărăm
    private FixedJoint joint;
    private DroneControllerAdvanced controller;

    // Cache la collider-ele dronei pentru a ignora coliziunea
    private Collider[] droneColliders;

    void Start()
    {
        controller = GetComponentInParent<DroneControllerAdvanced>();
        // Găsim toate colliderele dronei (picioare, corp, elice)
        if(controller != null)
            droneColliders = controller.GetComponentsInChildren<Collider>();
    }

    // 1. Detectarea (Când atingem pachetul)
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(targetTag))
        {
            objectInRange = other.attachedRigidbody;
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(targetTag) && other.attachedRigidbody == objectInRange)
        {
            objectInRange = null;
        }
    }

    // 2. Acțiunea de Prindere (Chemată de MissionControl)
    public bool TryGrab()
    {
        if (objectInRange == null || heldObject != null) return false;

        heldObject = objectInRange;
        
        // A. Dezactivăm coliziunea între Dronă și Pachet (Anti-Explozie)
        if (droneColliders != null)
        {
            Collider packageCol = heldObject.GetComponent<Collider>();
            foreach (var droneCol in droneColliders)
                Physics.IgnoreCollision(droneCol, packageCol, true);
        }

        // B. Poziționare vizuală (Snap la gheară)
        heldObject.transform.position = transform.position;
        heldObject.transform.rotation = transform.rotation;

        // C. Legătura Fizică (Joint)
        // Punem Joint-ul pe DRONĂ (pe acest obiect GrabberPoint) și îl legăm de cutie
        joint = gameObject.AddComponent<FixedJoint>();
        joint.connectedBody = heldObject;
        joint.breakForce = Mathf.Infinity;

        // D. Anunțăm Controlerul de greutate
        if(controller) controller.SetAttachedMass(heldObject.mass);

        return true;
    }

    // 3. Acțiunea de Eliberare
    public void Release()
    {
        // Rupem legătura
        if (joint != null)
        {
            Destroy(joint);
            joint = null;
        }

        if (heldObject != null)
        {
            // Reactivăm coliziunea (ca să cadă pe sol, nu prin dronă)
            if (droneColliders != null)
            {
                Collider packageCol = heldObject.GetComponent<Collider>();
                foreach (var droneCol in droneColliders)
                    Physics.IgnoreCollision(droneCol, packageCol, false);
            }

            heldObject = null;
        }

        // Resetăm greutatea dronei
        if(controller) controller.ClearAttachedMass();
    }

    // --- ACEASTA ESTE FUNCȚIA CARE LIPSEA (NUMITĂ CORECT) ---
    public bool IsTouchingPackage()
    {
        return objectInRange != null;
    }
}