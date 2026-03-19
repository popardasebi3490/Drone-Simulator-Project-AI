using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class WeatherManager : MonoBehaviour
{
    public static WeatherManager Instance;

    [Header("Live Weather API Integration")]
    public bool useRealWeatherAPI = true;
    public string city = "Brasov";
    public string apiKey = "80f52714ffee652a876029f77a026e34"; 

    [Header("Player Tracking")]
    public Transform playerDrone;

    [Header("Wind Settings (Overwritten by API if enabled)")]
    public bool enableWind = true;
    public Vector3 windDirection = new Vector3(1, 0, 0.5f);
    public float baseWindSpeed = 5f;
    public float gustStrength = 10f; 
    public float gustFrequency = 0.5f;

    [Header("Rain Settings (Overwritten by API if enabled)")]
    public bool enableRain = false;
    public ParticleSystem rainSystem; 
    public float rainHeightOffset = 15f;

    private float noiseOffset;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        noiseOffset = Random.Range(0f, 1000f);
        windDirection.Normalize();

        if (useRealWeatherAPI)
        {
            StartCoroutine(FetchRealWeather());
        }
    }

    void Update()
    {
        HandleRainLogic();
        FollowPlayer();
    }

    private IEnumerator FetchRealWeather()
    {
        string url = $"https://api.openweathermap.org/data/2.5/weather?q={city}&appid={apiKey}&units=metric";
        
        using (UnityWebRequest webRequest = UnityWebRequest.Get(url))
        {
            yield return webRequest.SendWebRequest();

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Weather API Error: " + webRequest.error);
            }
            else
            {
                string jsonResponse = webRequest.downloadHandler.text;
                
                // Simple string matching to avoid complex JSON parsing dependencies
                if (jsonResponse.Contains("\"main\":\"Rain\"") || jsonResponse.Contains("\"main\":\"Drizzle\"") || jsonResponse.Contains("\"main\":\"Thunderstorm\""))
                {
                    enableRain = true;
                    Debug.Log($"[WeatherManager] It is raining in {city}. Rain system activated.");
                }
                else
                {
                    enableRain = false;
                    Debug.Log($"[WeatherManager] Clear skies in {city}.");
                }

                // Extract wind speed
                int windIndex = jsonResponse.IndexOf("\"wind\":{\"speed\":");
                if (windIndex != -1)
                {
                    int startIndex = windIndex + 16;
                    int endIndex = jsonResponse.IndexOf(",", startIndex);
                    string speedStr = jsonResponse.Substring(startIndex, endIndex - startIndex);
                    
                    if (float.TryParse(speedStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out float realWindSpeed))
                    {
                        baseWindSpeed = realWindSpeed * 2f; // Multiplied for better physics feedback in-engine
                        Debug.Log($"[WeatherManager] Wind speed set to {baseWindSpeed} based on real live data.");
                    }
                }
            }
        }
    }

    private void HandleRainLogic()
    {
        if (rainSystem == null) return;

        var emission = rainSystem.emission;

        if (enableRain && !rainSystem.isPlaying)
        {
            emission.enabled = true;
            rainSystem.Play();
        }
        else if (!enableRain && rainSystem.isPlaying)
        {
            emission.enabled = false;
            rainSystem.Stop(); 
        }
    }

    private void FollowPlayer()
    {
        if (playerDrone != null && rainSystem != null && enableRain)
        {
            Vector3 targetPos = playerDrone.position + Vector3.up * rainHeightOffset;
            rainSystem.transform.position = targetPos;
        }
    }

    public Vector3 GetWindForce(Vector3 position)
    {
        if (!enableWind) return Vector3.zero;

        float time = Time.time * gustFrequency;
        float currentSpeed = baseWindSpeed + (Mathf.PerlinNoise(time, noiseOffset) * gustStrength);

        Vector3 turbulence = new Vector3(
            Mathf.PerlinNoise(time + 1, noiseOffset) - 0.5f,
            (Mathf.PerlinNoise(time + 2, noiseOffset) - 0.5f) * 0.5f, 
            Mathf.PerlinNoise(time + 3, noiseOffset) - 0.5f
        ) * 2f;

        return (windDirection * currentSpeed) + turbulence;
    }
}