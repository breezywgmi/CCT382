using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// A barrier that slides open and shut on a timer. It has a carving NavMeshObstacle,
/// so the NavMesh updates at runtime and guards re-route when the way is blocked.
/// </summary>
[RequireComponent(typeof(NavMeshObstacle))]
public class SlidingBarrier : MonoBehaviour
{
    public Vector3 openOffset = new Vector3(0f, 3.2f, 0f);
    public float openTime = 4f;
    public float closedTime = 4f;
    public float moveTime = 0.8f;
    public bool startClosed = true;

    public bool IsClosed { get; private set; }

    private Vector3 closedPos, openPos;
    private NavMeshObstacle obstacle;
    private float timer;
    private float moveT;

    private void Awake()
    {
        obstacle = GetComponent<NavMeshObstacle>();
        obstacle.carveOnlyStationary = false;
        obstacle.carving = true;
        closedPos = transform.position;
        openPos = closedPos + openOffset;
        IsClosed = startClosed;
        moveT = IsClosed ? 0f : 1f;
        transform.position = Vector3.Lerp(closedPos, openPos, moveT);
        obstacle.carving = moveT < 0.65f;
        timer = IsClosed ? closedTime : openTime;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            IsClosed = !IsClosed;
            timer = IsClosed ? closedTime : openTime;
            Debug.Log("[Barrier] " + (IsClosed ? "closing" : "opening"));
        }
        float target = IsClosed ? 0f : 1f;
        moveT = Mathf.MoveTowards(moveT, target, Time.deltaTime / Mathf.Max(0.05f, moveTime));
        transform.position = Vector3.Lerp(closedPos, openPos, Mathf.SmoothStep(0f, 1f, moveT));
        // Carve until the barrier is lifted clear of the agents' heads, so guards never path through it.
        obstacle.carving = moveT < 0.65f;
    }
}
