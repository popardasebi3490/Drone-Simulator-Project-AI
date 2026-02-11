using UnityEngine;

public class GPSJammer : MonoBehaviour
{
    [Header("Setări Bruiaj")]
    [Tooltip("Raza în metri în care bruiază semnalul")]
    public float jammingRadius = 30f; 
    
    [Tooltip("Cât de puternică e eroarea (în metri)")]
    [Range(0f, 50f)]
    public float jammingStrength = 15f; 

    // Desenăm raza în editor ca să o vezi
    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1, 0, 0, 0.3f); // Roșu transparent
        Gizmos.DrawSphere(transform.position, jammingRadius);
    }
}