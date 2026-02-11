using UnityEngine;

public class DroneGPS : MonoBehaviour
{
    [Header("Setări")]
    public bool enableGPSSimulation = true; 

    [Header("Status (Read Only)")]
    [Range(0, 100)] public float signalIntegrity = 100f;
    public Vector3 estimatedPosition; // Asta va tremura tare (pentru UI)
    public Vector3 currentDrift;      // Asta e fină (pentru Fizică)
    public bool isJammingActive = false;

    private float noiseOffset; 

    void Start()
    {
        noiseOffset = Random.Range(0f, 1000f);
        estimatedPosition = transform.position;
    }

    void Update()
    {
        if (!enableGPSSimulation)
        {
            signalIntegrity = 100f;
            isJammingActive = false;
            estimatedPosition = transform.position;
            currentDrift = Vector3.zero;
            return;
        }

        CalculateSignal();
        CalculatePositionWithGlitch();
    }

    void CalculateSignal()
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
        
        // --- CALCUL FIZIC (Drift Fin) ---
        if (isJammingActive)
        {
            float time = Time.time * 1.0f; // Am mărit viteza puțin
            float noiseX = Mathf.PerlinNoise(time, noiseOffset) - 0.5f;
            float noiseZ = Mathf.PerlinNoise(noiseOffset, time) - 0.5f;

            // Asta folosește drona ca să "alunece" fizic
            currentDrift = new Vector3(noiseX, 0, noiseZ) * totalInterference;
        }
        else
        {
            currentDrift = Vector3.Lerp(currentDrift, Vector3.zero, Time.deltaTime);
        }
    }

    void CalculatePositionWithGlitch()
    {
        // --- CALCUL VIZUAL (Glitch Haotic) ---
        // Luăm poziția reală + drift-ul fizic
        Vector3 basePos = transform.position + currentDrift;

        if (isJammingActive)
        {
            // Adăugăm un "Jitter" rapid și urât care se schimbă la fiecare frame
            // Asta face coordonatele să sară pe ecran
            float jitterIntensity = (100f - signalIntegrity) * 0.05f; // Cât de tare tremură
            Vector3 randomJitter = Random.insideUnitSphere * jitterIntensity;
            
            // Anulăm jitter-ul pe Y (altitudine) ca să fie mai ușor de citit, 
            // sau lasă-l dacă vrei haos total. Aici l-am lăsat.
            estimatedPosition = basePos + randomJitter;
        }
        else
        {
            estimatedPosition = basePos;
        }
    }

    public Vector3 GetCurrentPosition()
    {
        if (!enableGPSSimulation) return transform.position;
        return estimatedPosition;
    }
}