using UnityEngine;

public class DroneGPS : MonoBehaviour
{
    [Header("Simulation Settings")]
    public bool enableGPSSimulation = true; 

    [Header("Real-World Origin (Map Center)")]
    [Tooltip("Latitude and Longitude of the center of your Unity 3D map (0,0,0).")]
    public double originLatitude = 45.649266;  
    public double originLongitude = 25.601507; 

    [Header("Status (Read Only)")]
    [Range(0, 100)] public float signalIntegrity = 100f;
    public Vector3 estimatedPosition; 
    public Vector3 currentDrift;      
    public bool isJammingActive = false;

    private float noiseOffset; 
    private const double EarthRadius = 6378137.0; // Earth's equatorial radius in meters

    void Start()
    {
        noiseOffset = Random.Range(0f, 1000f);
        estimatedPosition = transform.position;
    }

    void Update()
    {
        if (!enableGPSSimulation)
        {
            ResetGPS();
            return;
        }

        CalculateSignal();
        CalculatePositionWithGlitch();
    }

    private void ResetGPS()
    {
        signalIntegrity = 100f;
        isJammingActive = false;
        estimatedPosition = transform.position;
        currentDrift = Vector3.zero;
    }

    private void CalculateSignal()
    {
        signalIntegrity = 100f;
        isJammingActive = false;
        float totalInterference = 0f;

        GPSJammer[] jammers = FindObjectsByType<GPSJammer>(FindObjectsSortMode.None);

        foreach (var jammer in jammers)
        {
            float dist = Vector3.Distance(transform.position, jammer.transform.position);
            if (dist < jammer.jammingRadius)
            {
                isJammingActive = true;
                float strength = Mathf.InverseLerp(jammer.jammingRadius, 0, dist);
                totalInterference += strength * jammer.jammingStrength;
            }
        }

        signalIntegrity = Mathf.Clamp(100f - (totalInterference * 5f), 0f, 100f);
        
        if (isJammingActive)
        {
            float noiseX = Mathf.PerlinNoise(Time.time, noiseOffset) - 0.5f;
            float noiseZ = Mathf.PerlinNoise(noiseOffset, Time.time) - 0.5f;
            currentDrift = new Vector3(noiseX, 0, noiseZ) * totalInterference;
        }
        else
        {
            currentDrift = Vector3.Lerp(currentDrift, Vector3.zero, Time.deltaTime);
        }
    }

    private void CalculatePositionWithGlitch()
    {
        Vector3 basePos = transform.position + currentDrift;

        if (isJammingActive)
        {
            float jitterIntensity = (100f - signalIntegrity) * 0.05f; 
            Vector3 randomJitter = Random.insideUnitSphere * jitterIntensity;
            randomJitter.y = 0; // Lock Y axis to prevent UI altitude unreadability
            
            estimatedPosition = basePos + randomJitter;
        }
        else
        {
            estimatedPosition = basePos;
        }
    }

    public Vector3 GetCurrentPosition()
    {
        return enableGPSSimulation ? estimatedPosition : transform.position;
    }

    /// <summary>
    /// Converts the local Unity coordinates (including jamming offsets) to real-world WGS84 coordinates.
    /// </summary>
    public Vector2 GetRealWorldCoordinates()
    {
        Vector3 currentPos = GetCurrentPosition();
        
        // Z-axis maps to Latitude (North/South)
        double latOffset = (currentPos.z / EarthRadius) * (180.0 / Mathf.PI);
        
        // X-axis maps to Longitude (East/West), adjusting for latitude convergence
        double lonOffset = (currentPos.x / (EarthRadius * Mathf.Cos((float)(Mathf.PI * originLatitude / 180.0)))) * (180.0 / Mathf.PI);

        return new Vector2((float)(originLatitude + latOffset), (float)(originLongitude + lonOffset));
    }
}