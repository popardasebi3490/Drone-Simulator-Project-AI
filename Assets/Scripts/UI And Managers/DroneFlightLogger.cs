using UnityEngine;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System;

[RequireComponent(typeof(DroneGPS))]
public class DroneFlightLogger : MonoBehaviour
{
    [Header("Logger Settings")]
    [Tooltip("How often to record the position (in seconds)")]
    public float recordInterval = 0.5f; 
    
    [Tooltip("Automatically save the file when you stop the game")]
    public bool saveOnQuit = true;

    [Header("Status (Read Only)")]
    public bool isLogging = false;
    public int recordedPoints = 0;

    private DroneGPS gps;
    // Stores the path: X = Longitude, Y = Latitude, Z = Altitude
    private List<Vector3> flightPath = new List<Vector3>(); 
    private float timer = 0f;

    void Start()
    {
        gps = GetComponent<DroneGPS>();
        StartLogging();
    }

    void Update()
    {
        // Press 'L' to manually save the log during flight
        if (Input.GetKeyDown(KeyCode.L))
        {
            ExportToKML();
        }

        if (!isLogging) return;

        timer += Time.deltaTime;
        if (timer >= recordInterval)
        {
            RecordWaypoint();
            timer = 0f;
        }
    }

    public void StartLogging()
    {
        isLogging = true;
        flightPath.Clear();
        recordedPoints = 0;
        Debug.Log("[FlightLogger] Started recording flight path.");
    }

    public void StopLogging()
    {
        isLogging = false;
        Debug.Log("[FlightLogger] Stopped recording.");
    }

    private void RecordWaypoint()
    {
        if (gps == null) return;

        // Get the real world coordinates (X = Lat, Y = Lon)
        Vector2 realGps = gps.GetRealWorldCoordinates();
        
        // Get the local altitude (Y axis in Unity)
        float altitude = gps.GetCurrentPosition().y;

        // Store as: X = Longitude, Y = Latitude, Z = Altitude (Google Earth standard)
        flightPath.Add(new Vector3(realGps.y, realGps.x, altitude));
        recordedPoints++;
    }

    /// <summary>
    /// Generates a .kml file that can be double-clicked to open in Google Earth.
    /// </summary>
    public void ExportToKML()
    {
        if (flightPath.Count == 0)
        {
            Debug.LogWarning("[FlightLogger] No path data to export.");
            return;
        }

        // Generate a unique filename based on the current date and time
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string fileName = $"DroneFlightLog_{timestamp}.kml";
        
        // Save it in the root folder of the Unity project
        string filePath = Path.Combine(Application.dataPath, "../", fileName);

        StringBuilder sb = new StringBuilder();

        // Write the KML Header (XML format)
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        sb.AppendLine("<kml xmlns=\"http://www.opengis.net/kml/2.2\">");
        sb.AppendLine("  <Document>");
        sb.AppendLine($"    <name>Flight Log {timestamp}</name>");
        sb.AppendLine("    <description>Exported from Unity Drone Simulator</description>");
        
        // Define the line style (Red line, 4px thick)
        sb.AppendLine("    <Style id=\"redLine\">");
        sb.AppendLine("      <LineStyle>");
        sb.AppendLine("        <color>ff0000ff</color>"); 
        sb.AppendLine("        <width>4</width>");
        sb.AppendLine("      </LineStyle>");
        sb.AppendLine("    </Style>");

        // Create the Path element
        sb.AppendLine("    <Placemark>");
        sb.AppendLine("      <name>Drone Path</name>");
        sb.AppendLine("      <styleUrl>#redLine</styleUrl>");
        sb.AppendLine("      <LineString>");
        sb.AppendLine("        <extrude>1</extrude>"); // Draws a wall down to the ground
        sb.AppendLine("        <tessellate>1</tessellate>");
        sb.AppendLine("        <altitudeMode>relativeToGround</altitudeMode>");
        sb.AppendLine("        <coordinates>");

        // Add all recorded coordinates
        foreach (Vector3 point in flightPath)
        {
            // Format: Longitude, Latitude, Altitude
            // Note: KML uses periods for decimals, so we use InvariantCulture
            sb.AppendLine($"          {point.x.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                          $"{point.y.ToString(System.Globalization.CultureInfo.InvariantCulture)}," +
                          $"{point.z.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
        }

        // Close the XML tags
        sb.AppendLine("        </coordinates>");
        sb.AppendLine("      </LineString>");
        sb.AppendLine("    </Placemark>");
        sb.AppendLine("  </Document>");
        sb.AppendLine("</kml>");

        // Write to file
        File.WriteAllText(filePath, sb.ToString());
        Debug.Log($"[FlightLogger] Successfully exported KML file to: {filePath}");
    }

    // Automatically save when we exit Play Mode
    void OnApplicationQuit()
    {
        if (saveOnQuit)
        {
            ExportToKML();
        }
    }
}