using UnityEngine;

public class GPSJammer : MonoBehaviour
{
    [Header("Jamming Settings")]
    [Tooltip("Radius in meters where the signal is jammed")]
    public float jammingRadius = 30f; 
    
    [Tooltip("Severity of the positional error (in meters)")]
    [Range(0f, 50f)]
    public float jammingStrength = 15f; 

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1, 0, 0, 0.3f); 
        Gizmos.DrawSphere(transform.position, jammingRadius);
    }
}