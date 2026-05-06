using UnityEngine;

public class DroneGPS : MonoBehaviour
{
    [Header("Simulation Settings")]
    public bool enableGPSSimulation = true; 

    [Header("Real-World Origin (UNITBV Corp P)")]
    public double originLatitude = 45.649266;  
    public double originLongitude = 25.601507; 

    [Header("Sensor Fusion / Dead Reckoning")]
    public bool enableSensorRecalibration = false;
    public float recalibrationStrength = 2.0f;

    [Header("Status (Read Only)")]
    [Range(0, 100)] public float signalIntegrity = 100f;
    public Vector3 estimatedPosition; 
    public Vector3 currentDrift;      
    public bool isJammingActive = false;

    private float noiseOffset; 
    private const double EarthRadius = 6378137.0; 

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
            Vector3 rawDrift = new Vector3(noiseX, 0, noiseZ) * totalInterference;

            if (enableSensorRecalibration)
            {
                // IMU fallback: cancel physical drift when sensor fusion is active
                currentDrift = Vector3.Lerp(currentDrift, Vector3.zero, Time.deltaTime * recalibrationStrength);
            }
            else
            {
                // Rely purely on jammed GPS data
                currentDrift = rawDrift;
            }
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
            randomJitter.y = 0; 
            
            if (enableSensorRecalibration)
            {
                // Smooth UI coordinates by interpolating towards actual physical position
                estimatedPosition = Vector3.Lerp(estimatedPosition, transform.position, Time.deltaTime * recalibrationStrength);
            }
            else
            {
                // UI shows chaotic jumps
                estimatedPosition = basePos + randomJitter;
            }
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

    public Vector2 GetRealWorldCoordinates()
    {
        Vector3 currentPos = GetCurrentPosition();
        
        double latOffset = (currentPos.z / EarthRadius) * (180.0 / Mathf.PI);
        double lonOffset = (currentPos.x / (EarthRadius * Mathf.Cos((float)(Mathf.PI * originLatitude / 180.0)))) * (180.0 / Mathf.PI);

        return new Vector2((float)(originLatitude + latOffset), (float)(originLongitude + lonOffset));
    }
}