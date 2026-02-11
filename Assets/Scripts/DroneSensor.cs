using UnityEngine;
using System.Linq;

public class DroneSensor : MonoBehaviour
{
    private DroneControllerAdvanced controller;

    [Header("Setări Senzor Globale")]
    public float sensorRange = 15f; 
    public LayerMask obstacleLayer;
    public float sensorOffset = 0.25f; 
    public float sensorVerticalOffset = -0.1f; 

    [Header("Efecte Meteo")]
    [Tooltip("Cât de mult scade raza senzorilor când plouă")]
    public float rainSensorRange = 6f; 
    private float defaultSensorRange;  
    // ------------------------------------------------

    [System.Serializable]
    public class SensorData
    {
        public bool isObstructed = false;
        public string tag = "None";
        public float distance = float.MaxValue;
        
        // --- ADĂUGAT PENTRU ADVERSARIAL ---
        public Vector3 hitPoint = Vector3.zero; // Locația exactă a obstacolului/fantomei
    }

    [Header("Configurație Grilă Orizontală")]
    public float gridAngleH = 60f;
    public int gridCountH = 7;
    public float gridAngleV = 30f;
    public int gridCountV = 3;

    [Header("Configurație Senzori Verticali")]
    public float verticalSensorRange = 5f;
    public float verticalSensorAngle = 30f;
    public int verticalSensorCount = 5;

    [Header("Date Senzori (Citite de AI)")]
    public SensorData frontSensor = new SensorData();
    public SensorData rightSensor = new SensorData();
    public SensorData leftSensor = new SensorData(); 
    public SensorData backSensor = new SensorData(); 
    public SensorData upSensor = new SensorData();
    public SensorData downSensor = new SensorData();

    void Start()
    {
        controller = GetComponent<DroneControllerAdvanced>();
        defaultSensorRange = sensorRange;
    }

    void FixedUpdate()
    {
        // --- LOGICA DE PLOAIE ---
        if (WeatherManager.Instance != null)
        {
            if (WeatherManager.Instance.enableRain)
                sensorRange = Mathf.MoveTowards(sensorRange, rainSensorRange, Time.fixedDeltaTime * 2f);
            else
                sensorRange = Mathf.MoveTowards(sensorRange, defaultSensorRange, Time.fixedDeltaTime * 5f);
        }

        if (controller == null || !controller.sensorsActive)
        {
            ResetAllSensors();
            return;
        }

        Quaternion yawRotation = Quaternion.Euler(0, transform.rotation.eulerAngles.y, 0);

        UpdateGridSensor(Vector3.forward, yawRotation, gridAngleH, gridCountH, gridAngleV, gridCountV, sensorRange, ref frontSensor);
        UpdateGridSensor(Vector3.right, yawRotation, gridAngleH, gridCountH, gridAngleV, gridCountV, sensorRange, ref rightSensor);
        UpdateGridSensor(-Vector3.right, yawRotation, gridAngleH, gridCountH, gridAngleV, gridCountV, sensorRange, ref leftSensor);
        UpdateGridSensor(-Vector3.forward, yawRotation, gridAngleH, gridCountH, gridAngleV, gridCountV, sensorRange, ref backSensor);

        UpdateFanSensor(Vector3.up, yawRotation, verticalSensorAngle, verticalSensorCount, verticalSensorRange, ref upSensor);
        UpdateFanSensor(Vector3.down, yawRotation, verticalSensorAngle, verticalSensorCount, verticalSensorRange, ref downSensor);
    }

    // =========================================================================================
    // MODIFICARE PRINCIPALA: VIZUALIZARE IN EDITOR (FARA PLAY)
    // =========================================================================================
    void OnDrawGizmos()
    {
        if (!Application.isPlaying)
        {
            Quaternion yawRotation = Quaternion.Euler(0, transform.rotation.eulerAngles.y, 0);

            DrawGridGizmo(Vector3.forward, yawRotation, gridAngleH, gridCountH, gridAngleV, gridCountV, sensorRange); 
            DrawGridGizmo(Vector3.right, yawRotation, gridAngleH, gridCountH, gridAngleV, gridCountV, sensorRange);   
            DrawGridGizmo(-Vector3.right, yawRotation, gridAngleH, gridCountH, gridAngleV, gridCountV, sensorRange);  
        }
    }

    void DrawGridGizmo(Vector3 baseDirection, Quaternion yawRotation, float totalAngleH, int countH, float totalAngleV, int countV, float range)
    {
        // (Logica Gizmos ramane neschimbata pentru curatenie, e doar vizuala)
        // ... Daca vrei codul full de gizmos il pot lasa, dar ocupa mult spatiu ...
        // ... Presupunem ca ramane cel din mesajul tau ...
         Vector3 verticalOffsetVec = Vector3.up * sensorVerticalOffset;
        Vector3 horizontalOffsetVec = yawRotation * baseDirection * sensorOffset;
        Vector3 rayOriginBase = transform.position + verticalOffsetVec + horizontalOffsetVec;

        for (int i = 0; i < countH; i++)
        {
            float angleStepH = (countH > 1) ? totalAngleH / (countH - 1) : 0;
            float currentAngleH = (countH > 1) ? -totalAngleH / 2 + i * angleStepH : 0;
            Quaternion rotationH = Quaternion.AngleAxis(currentAngleH, Vector3.up);
            Vector3 verticalRotationAxis = yawRotation * Quaternion.LookRotation(baseDirection) * Vector3.right;

            for (int j = 0; j < countV; j++)
            {
                float angleStepV = (countV > 1) ? totalAngleV / (countV - 1) : 0;
                float currentAngleV = (countV > 1) ? -totalAngleV / 2 + j * angleStepV : 0;
                Quaternion rotationV = Quaternion.AngleAxis(currentAngleV, verticalRotationAxis); 

                Vector3 rayDirection = rotationH * rotationV * baseDirection;
                rayDirection = yawRotation * rayDirection; 
                
                Gizmos.color = Color.green;
                // Folosim QueryTriggerInteraction.Collide si aici pentru consistency
                if (Physics.Raycast(rayOriginBase, rayDirection, out RaycastHit hit, range, obstacleLayer, QueryTriggerInteraction.Collide))
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawLine(rayOriginBase, hit.point);
                }
                else
                {
                    Gizmos.DrawLine(rayOriginBase, rayOriginBase + rayDirection * range);
                }
            }
        }
    }

    void DrawFanGizmo(Vector3 baseDirection, Quaternion yawRotation, float totalAngle, int count, float range)
    {
        // ... Idem Gizmos Fan ...
         Vector3 rayOriginBase = transform.position; 
        Vector3 rotationAxis = (baseDirection == Vector3.up || baseDirection == Vector3.down) ? Vector3.forward : Vector3.up;

        for (int i = 0; i < count; i++)
        {
            float angleStep = (count > 1) ? totalAngle / (count - 1) : 0;
            float currentAngle = (count > 1) ? -totalAngle / 2 + i * angleStep : 0;
            Quaternion angleRotation = Quaternion.AngleAxis(currentAngle, rotationAxis);
            Vector3 rayDirection = angleRotation * baseDirection;
            rayDirection = yawRotation * rayDirection; 

            Gizmos.color = Color.green;
            if (Physics.Raycast(rayOriginBase, rayDirection, out RaycastHit hit, range, obstacleLayer, QueryTriggerInteraction.Collide))
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(rayOriginBase, hit.point);
            }
            else
            {
                Gizmos.DrawLine(rayOriginBase, rayOriginBase + rayDirection * range);
            }
        }
    }
    // =========================================================================================

    void UpdateGridSensor(Vector3 baseDirection, Quaternion yawRotation, float totalAngleH, int countH, float totalAngleV, int countV, float range, ref SensorData sensor)
    {
        ResetSensor(ref sensor);
        float minHitDistance = float.MaxValue;
        string closestTag = "None";
        Vector3 closestHitPoint = Vector3.zero; // ADĂUGAT

        Vector3 verticalOffsetVec = Vector3.up * sensorVerticalOffset;
        Vector3 horizontalOffsetVec = yawRotation * baseDirection * sensorOffset;
        Vector3 rayOriginBase = transform.position + verticalOffsetVec + horizontalOffsetVec;

        for (int i = 0; i < countH; i++)
        {
            float angleStepH = (countH > 1) ? totalAngleH / (countH - 1) : 0;
            float currentAngleH = (countH > 1) ? -totalAngleH / 2 + i * angleStepH : 0;
            Quaternion rotationH = Quaternion.AngleAxis(currentAngleH, Vector3.up);
            
            Vector3 verticalRotationAxis = yawRotation * Quaternion.LookRotation(baseDirection) * Vector3.right;

            for (int j = 0; j < countV; j++)
            {
                float angleStepV = (countV > 1) ? totalAngleV / (countV - 1) : 0;
                float currentAngleV = (countV > 1) ? -totalAngleV / 2 + j * angleStepV : 0;
                Quaternion rotationV = Quaternion.AngleAxis(currentAngleV, verticalRotationAxis); 

                Vector3 rayDirection = rotationH * rotationV * baseDirection;
                rayDirection = yawRotation * rayDirection; 

                CheckRay(rayOriginBase, rayDirection, range, ref sensor, ref minHitDistance, ref closestTag, ref closestHitPoint);
            }
        }
        if (sensor.isObstructed) 
        { 
            sensor.distance = minHitDistance; 
            sensor.tag = closestTag; 
            sensor.hitPoint = closestHitPoint; // SALVĂM LOCAȚIA
        }
    }

    void UpdateFanSensor(Vector3 baseDirection, Quaternion yawRotation, float totalAngle, int count, float range, ref SensorData sensor)
    {
        ResetSensor(ref sensor);
        float minHitDistance = float.MaxValue;
        string closestTag = "None";
        Vector3 closestHitPoint = Vector3.zero; // ADĂUGAT

        Vector3 rayOriginBase = transform.position; 
        Vector3 rotationAxis = (baseDirection == Vector3.up || baseDirection == Vector3.down) ? Vector3.forward : Vector3.up;

        for (int i = 0; i < count; i++)
        {
            float angleStep = (count > 1) ? totalAngle / (count - 1) : 0;
            float currentAngle = (count > 1) ? -totalAngle / 2 + i * angleStep : 0;
            Quaternion angleRotation = Quaternion.AngleAxis(currentAngle, rotationAxis);
            Vector3 rayDirection = angleRotation * baseDirection;
            rayDirection = yawRotation * rayDirection; 

            CheckRay(rayOriginBase, rayDirection, range, ref sensor, ref minHitDistance, ref closestTag, ref closestHitPoint);
        }
        if (sensor.isObstructed) 
        { 
            sensor.distance = minHitDistance; 
            sensor.tag = closestTag;
            sensor.hitPoint = closestHitPoint; // SALVĂM LOCAȚIA
        }
    }

    // MODIFICAT PENTRU A SUPORTA FANTOMA ȘI LOCAȚIA
    void CheckRay(Vector3 origin, Vector3 direction, float range, ref SensorData sensor, ref float minHit, ref string tag, ref Vector3 hitPoint)
    {
        Ray ray = new Ray(origin, direction);
        Color rayColor = Color.green;

        // QueryTriggerInteraction.Collide -> Detecteaza si Trigger-ele (Fantoma)
        if (Physics.Raycast(ray, out RaycastHit hit, range, obstacleLayer, QueryTriggerInteraction.Collide))
        {
            sensor.isObstructed = true; 
            if (hit.distance < minHit)
            {
                minHit = hit.distance;
                tag = hit.collider.tag;
                hitPoint = hit.point; // SALVĂM LOCAȚIA
            }
            rayColor = Color.red;
        }
        Debug.DrawRay(origin, direction * (sensor.isObstructed ? minHit : range), rayColor);
    }

    void ResetSensor(ref SensorData sensor)
    {
        sensor.isObstructed = false;
        sensor.tag = "None";
        sensor.distance = float.MaxValue;
        sensor.hitPoint = Vector3.zero; // RESET
    }

    void ResetAllSensors()
    {
        ResetSensor(ref frontSensor);
        ResetSensor(ref rightSensor);
        ResetSensor(ref leftSensor);
        ResetSensor(ref backSensor);
        ResetSensor(ref upSensor);
        ResetSensor(ref downSensor);
    }
}