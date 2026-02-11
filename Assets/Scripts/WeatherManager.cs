using UnityEngine;

public class WeatherManager : MonoBehaviour
{
    public static WeatherManager Instance;

    [Header("Setări Vânt")]
    public bool enableWind = true;
    public Vector3 windDirection = new Vector3(1, 0, 0.5f);
    public float baseWindSpeed = 5f;
    public float gustStrength = 10f; 
    public float gustFrequency = 0.5f;

    [Header("Setări Ploaie")]
    public bool enableRain = false;
    public ParticleSystem rainSystem; 
    
    private float noiseOffset;

    void Awake()
    {
        Instance = this;
        noiseOffset = Random.Range(0f, 1000f);
        if (windDirection == Vector3.zero) windDirection = Vector3.forward;
        windDirection.Normalize();
    }

    void Update()
    {
        if (rainSystem != null)
        {
            var emission = rainSystem.emission;
            emission.enabled = enableRain;
        }
    }

    public Vector3 GetWindForce(Vector3 position)
    {
        if (!enableWind) return Vector3.zero;


        float time = Time.time * gustFrequency;
        float noise = Mathf.PerlinNoise(time, noiseOffset); 

        float currentSpeed = baseWindSpeed + (noise * gustStrength);

        Vector3 turbulence = new Vector3(
            Mathf.PerlinNoise(time + 1, noiseOffset) - 0.5f,
            (Mathf.PerlinNoise(time + 2, noiseOffset) - 0.5f) * 0.5f, 
            Mathf.PerlinNoise(time + 3, noiseOffset) - 0.5f
        ) * 2f;

        return (windDirection * currentSpeed) + turbulence;
    }
}