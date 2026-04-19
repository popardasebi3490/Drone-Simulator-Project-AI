using UnityEngine;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System;

[RequireComponent(typeof(DroneGPS))]
public class DroneFlightLogger : MonoBehaviour
{
    [Header("Control")]
    [Tooltip("Check this box in the Inspector to start recording. Uncheck to stop and save.")]
    public bool isLogging = false;

    [Header("Settings")]
    public float recordInterval = 0.5f; 
    public bool saveOnQuit = true;

    [Header("Status (Read Only)")]
    public int recordedPoints = 0;

    private DroneGPS gps;
    private List<Vector3> flightPath = new List<Vector3>(); 
    private float timer = 0f;
    private bool wasLogging = false;

    void Start()
    {
        gps = GetComponent<DroneGPS>();
        // Ensure the logger starts in sync with the Inspector state
        wasLogging = isLogging;
        if (isLogging) StartLogging();
    }

    void Update()
    {
        // Detect toggle change in the Inspector
        if (isLogging && !wasLogging) 
        {
            StartLogging();
        }
        else if (!isLogging && wasLogging) 
        {
            StopLogging();
            ExportToKML();
        }

        wasLogging = isLogging;

        if (!isLogging) return;

        timer += Time.deltaTime;
        if (timer >= recordInterval)
        {
            RecordWaypoint();
            timer = 0f;
        }
    }

    private void StartLogging()
    {
        flightPath.Clear();
        recordedPoints = 0;
        Debug.Log("[FlightLogger] Recording started.");
    }

    private void StopLogging()
    {
        Debug.Log("[FlightLogger] Recording stopped.");
    }

    private void RecordWaypoint()
    {
        if (gps == null) return;

        Vector2 realGps = gps.GetRealWorldCoordinates();
        float altitude = gps.GetCurrentPosition().y;

        // KML format: Longitude, Latitude, Altitude
        flightPath.Add(new Vector3(realGps.y, realGps.x, altitude));
        recordedPoints++;
    }

    public void ExportToKML()
    {
        if (flightPath.Count == 0) return;

        string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string fileName = $"DroneFlightLog_{timestamp}.kml";
        string filePath = Path.Combine(Application.dataPath, "../", fileName);

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.AppendLine("<kml xmlns=\"http://www.opengis.net/kml/2.2\">");
        sb.AppendLine("  <Document>");
        sb.AppendLine($"    <name>Flight Log {timestamp}</name>");
        sb.AppendLine("    <Style id=\"redLine\"><LineStyle><color>ff0000ff</color><width>4</width></LineStyle></Style>");
        sb.AppendLine("    <Placemark>");
        sb.AppendLine("      <styleUrl>#redLine</styleUrl>");
        sb.AppendLine("      <LineString>");
        sb.AppendLine("        <altitudeMode>relativeToGround</altitudeMode>");
        sb.AppendLine("        <coordinates>");

        foreach (Vector3 point in flightPath)
        {
            sb.AppendLine($"          {point.x.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                          $"{point.y.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                          $"{point.z.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        }

        sb.AppendLine("        </coordinates>");
        sb.AppendLine("      </LineString>");
        sb.AppendLine("    </Placemark>");
        sb.AppendLine("  </Document>");
        sb.AppendLine("</kml>");

        File.WriteAllText(filePath, sb.ToString());
        Debug.Log($"[FlightLogger] KML exported: {filePath}");
    }

    void OnApplicationQuit()
    {
        if (saveOnQuit && isLogging) ExportToKML();
    }
}