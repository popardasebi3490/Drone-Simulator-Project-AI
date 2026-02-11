using UnityEngine;
using TMPro; // <--- Aici e schimbarea importantă: folosim librăria TMP

public class DroneTelemetryUI : MonoBehaviour
{
    public DroneGPS targetDrone;
    public TextMeshProUGUI infoText; // <--- Folosim componenta TMP, nu Text simplu

    void Update()
    {
        if (targetDrone == null) return;

        // Luăm poziția (care poate fi bruiată sau nu)
        Vector3 pos = targetDrone.GetCurrentPosition(); 
        float signal = targetDrone.signalIntegrity;

        // Stabilim culoarea în funcție de semnal (Verde = Bun, Roșu = Bruiat)
        string statusColor = signal > 50 ? "green" : "red";
        string statusMsg = signal > 50 ? "GPS LOCK" : "WARNING: JAMMING";

        // Construim textul. TMP suportă tag-uri de culoare HTML (ex: <color=red>)
        string displayText = $"SYSTEM STATUS: <color={statusColor}><b>{statusMsg}</b></color>\n" +
                             $"SIGNAL STRENGTH: {signal:F0}%\n" +
                             $"----------------\n" +
                             $"LAT (X): {pos.x:F2}\n" +
                             $"ALT (Y): {pos.y:F2}\n" +
                             $"LON (Z): {pos.z:F2}";

        if (infoText != null)
            infoText.text = displayText;
    }
}