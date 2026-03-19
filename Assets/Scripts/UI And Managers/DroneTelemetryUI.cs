using UnityEngine;
using TMPro; 

public class DroneTelemetryUI : MonoBehaviour
{
    [Header("UI References")]
    public DroneGPS targetDrone;
    public TextMeshProUGUI infoText; 

    void Update()
    {
        if (targetDrone == null || infoText == null) return;

        Vector3 localPos = targetDrone.GetCurrentPosition(); 
        Vector2 realGps = targetDrone.GetRealWorldCoordinates(); 
        float signal = targetDrone.signalIntegrity;

        string statusColor = signal > 50 ? "green" : "red";
        string statusMsg = signal > 50 ? "GPS LOCK" : "WARNING: JAMMING";

        infoText.text = $"SYSTEM STATUS: <color={statusColor}><b>{statusMsg}</b></color>\n" +
                        $"SIGNAL STRENGTH: {signal:F0}%\n" +
                        $"----------------\n" +
                        $"ALT (Y): {localPos.y:F2}m\n" +
                        $"<color=yellow>REAL LAT: {realGps.x:F6}</color>\n" + 
                        $"<color=yellow>REAL LON: {realGps.y:F6}</color>";
    }
}