using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Sensors;
using Unity.MLAgents.Actuators;

[RequireComponent(typeof(DroneControllerAdvanced))]
public class DroneAgent : Agent
{
    [Header("References")]
    public Transform pickupTarget;
    public Transform dropZone;

    private DroneControllerAdvanced controller;
    private Rigidbody rb;
    private bool carryingObject = false;
    private float previousDistance;

    public override void Initialize()
    {
        controller = GetComponent<DroneControllerAdvanced>();
        rb = GetComponent<Rigidbody>();
    }

    public override void OnEpisodeBegin()
    {
        carryingObject = false;
        controller.isAutonomousMode = true;
        controller.motorsActive = true;

        transform.position = new Vector3(
            Random.Range(-5f, 5f),
            controller.defaultHoverHeight + 1f,
            Random.Range(-5f, 5f)
        );

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        pickupTarget.position = new Vector3(Random.Range(-8f, 8f), 0.5f, Random.Range(-8f, 8f));
        dropZone.position = new Vector3(Random.Range(-8f, 8f), 0.5f, Random.Range(-8f, 8f));

        previousDistance = GetDistanceToCurrentTarget();
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        Vector3 targetPos = carryingObject ? dropZone.position : pickupTarget.position;

        sensor.AddObservation(transform.position / 20f);
        sensor.AddObservation(rb.linearVelocity / 10f);
        sensor.AddObservation(targetPos / 20f);
        sensor.AddObservation(Vector3.Distance(transform.position, targetPos) / 20f);
        sensor.AddObservation(carryingObject ? 1f : 0f);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        controller.forwardInput = Mathf.Clamp(actions.ContinuousActions[0], -1f, 1f);
        controller.strafeInput = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);
        controller.yawInput = Mathf.Clamp(actions.ContinuousActions[2], -1f, 1f);

        float currentDistance = GetDistanceToCurrentTarget();
        AddReward((previousDistance - currentDistance) * 0.5f);
        previousDistance = currentDistance;

        if (!carryingObject && currentDistance < 1.5f)
        {
            carryingObject = true;
            AddReward(1.5f);
        }

        if (carryingObject && currentDistance < 1.5f)
        {
            AddReward(3f);
            EndEpisode();
        }

        if (transform.position.y < 0)
        {
            AddReward(-1f);
            EndEpisode();
        }

        AddReward(-0.00005f); 
    }

    private float GetDistanceToCurrentTarget()
    {
        return Vector3.Distance(transform.position, carryingObject ? dropZone.position : pickupTarget.position);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var actions = actionsOut.ContinuousActions;
        actions[0] = Input.GetAxis("Vertical");
        actions[1] = Input.GetAxis("Horizontal");
        actions[2] = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
    }
}