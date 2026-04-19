using UnityEngine;
using UnityEngine.Networking;
using System.Collections;

public class WeatherManager : MonoBehaviour
{
    public static WeatherManager Instance;

    [Header("Live Weather API Integration")]
    public bool useRealWeatherAPI = true;
    public string city = "Brasov";
    public string apiKey = "PUNE_CHEIA_AICI"; 
    public float updateIntervalSeconds = 300f; 

    [Header("Player Tracking")]
    public Transform playerDrone;

    [Header("Wind Settings (Overwritten by API)")]
    public bool enableWind = true;
    public Vector3 windDirection = new Vector3(1, 0, 0.5f);
    public float baseWindSpeed = 5f;
    public float gustStrength = 10f; 
    public float gustFrequency = 0.5f;

    [Header("Rain Settings (Overwritten by API)")]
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
            StartCoroutine(WeatherUpdateLoop());
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.M) && useRealWeatherAPI)
        {
            Debug.Log("[WeatherManager] Manual weather refresh requested.");
            StartCoroutine(FetchRealWeather());
        }

        HandleRainLogic();
        FollowPlayer();
    }

    private IEnumerator WeatherUpdateLoop()
    {
        while (true)
        {
            yield return StartCoroutine(FetchRealWeather());
            yield return new WaitForSeconds(updateIntervalSeconds);
        }
    }

    private IEnumerator FetchRealWeather()
    {
        string url = $"https://api.openweathermap.org/data/2.5/weather?q={city}&appid={apiKey}&units=metric";
        
        using (UnityWebRequest webRequest = UnityWebRequest.Get(url))
        {
            yield return webRequest.SendWebRequest();

            if (webRequest.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("[WeatherManager] API Error: " + webRequest.error);
            }
            else
            {
                string jsonResponse = webRequest.downloadHandler.text;
                
                // Parse weather description
                string weatherDesc = "unknown";
                int descIndex = jsonResponse.IndexOf("\"description\":\"");
                if (descIndex != -1)
                {
                    int startIndex = descIndex + 15;
                    int endIndex = jsonResponse.IndexOf("\"", startIndex);
                    weatherDesc = jsonResponse.Substring(startIndex, endIndex - startIndex);
                }

                // Parse real wind speed
                float realWindSpeed = 0f;
                int windIndex = jsonResponse.IndexOf("\"wind\":{\"speed\":");
                if (windIndex != -1)
                {
                    int startIndex = windIndex + 16;
                    int endIndex = jsonResponse.IndexOf(",", startIndex);
                    string speedStr = jsonResponse.Substring(startIndex, endIndex - startIndex);
                    float.TryParse(speedStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out realWindSpeed);
                }

                // Parse temperature (NOU)
                float temperature = 0f;
                int tempIndex = jsonResponse.IndexOf("\"temp\":");
                if (tempIndex != -1)
                {
                    int startIndex = tempIndex + 7;
                    int endIndex = jsonResponse.IndexOf(",", startIndex);
                    string tempStr = jsonResponse.Substring(startIndex, endIndex - startIndex);
                    float.TryParse(tempStr, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out temperature);
                }

                baseWindSpeed = realWindSpeed * 2f; 
                
                if (jsonResponse.Contains("\"main\":\"Rain\"") || jsonResponse.Contains("\"main\":\"Drizzle\"") || jsonResponse.Contains("\"main\":\"Thunderstorm\""))
                {
                    enableRain = true;
                }
                else
                {
                    enableRain = false;
                }

                // Acum afișează și gradele Celsius!
                Debug.Log($"[LIVE WEATHER] City: {city} | Temp: {temperature}°C | Condition: {weatherDesc} | Wind: {realWindSpeed} m/s | Rain Active: {enableRain}");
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
            rainSystem.transform.position = playerDrone.position + Vector3.up * rainHeightOffset;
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
            Mathf.PerlinNoise(time + 3, noiseOffset) - 0.5f) * 2f;
            
        return (windDirection * currentSpeed) + turbulence;
    }
}