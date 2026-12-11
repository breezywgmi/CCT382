using UnityEngine;

/// <summary>
/// Keeps the camera inside the level. If a wall is between the player and the camera,
/// the camera is pulled forward to just in front of that wall. Runs after Cinemachine.
/// </summary>
[DefaultExecutionOrder(500)]
public class CameraObstructionFix : MonoBehaviour
{
    public Transform target;
    public float heightOffset = 1.2f;
    public float radius = 0.25f;
    public float minDistance = 0.7f;
    public LayerMask obstacles = 1; // Default layer: level walls and cover

    private void LateUpdate()
    {
        if (target == null)
        {
            var motor = FindAnyObjectByType<PlayerMotor>();
            if (motor == null) return;
            target = motor.transform;
        }

        Vector3 origin = target.position + Vector3.up * heightOffset;
        Vector3 toCam = transform.position - origin;
        float dist = toCam.magnitude;
        if (dist < 0.01f) return;
        Vector3 dir = toCam / dist;

        RaycastHit hit;
        if (Physics.SphereCast(origin, radius, dir, out hit, dist, obstacles, QueryTriggerInteraction.Ignore))
            transform.position = origin + dir * Mathf.Max(minDistance, hit.distance);
    }
}
