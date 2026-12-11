using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public enum GuardState { Patrol, Alert, Investigate, Chase, Attack }

/// <summary>
/// Enemy guard. A clean enum state machine (Patrol, Alert, Investigate, Chase, Attack)
/// that moves with a NavMeshAgent, sees with a vision cone + line-of-sight raycast,
/// and shows its state with colour, a world-space label, a detection meter and a cone.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
public class GuardAI : MonoBehaviour, IDamageable
{
    [Header("Patrol")]
    public Transform[] waypoints;
    public float patrolSpeed = 2.2f;
    public float waypointPause = 1f;

    [Header("Vision")]
    public float viewDistance = 14f;
    [Range(10f, 180f)] public float viewAngle = 90f;
    public float eyeHeight = 1.6f;
    public float crouchViewMultiplier = 0.5f;
    public LayerMask sightBlockers = ~0;
    public float detectTime = 0.6f;

    [Header("Behaviour")]
    public float alertTime = 1.2f;
    public float chaseSpeed = 4.5f;
    public float loseSightTime = 2f;
    public float investigateLookTime = 4f;
    public float attackRange = 1.8f;
    public float attackInterval = 1.2f;
    public float attackDamage = 10f;

    [Header("Health")]
    public float maxHealth = 100f;
    public float respawnDelay = 8f;

    [Header("Shared data (assigned by setup)")]
    public HealthSO playerHealth;
    public FloatVariableSO defeatedCount;
    public GameEventSO onDefeated;

    [Header("Telegraphing (assigned by setup)")]
    public Renderer bodyRenderer;
    public Text stateLabel;
    public Slider detectionMeter;
    public Transform labelRoot;
    public LineRenderer coneLine;
    public Material coneMaterial;

    public GuardState State { get; private set; }
    public float Detection { get; private set; }

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private NavMeshAgent agent;
    private PlayerMotor player;
    private Transform playerTf;
    private MaterialPropertyBlock block;
    private Color stateColor = Color.green;
    private Color flashColor = Color.white;
    private float flashUntil;
    private float health;
    private bool dead;
    private Collider[] cols;
    private Renderer[] rends;

    private int waypointIndex;
    private float pauseUntil;
    private bool waiting;
    private float stateEnterTime;
    private float lastSeenTime;
    private Vector3 lastKnownPos;
    private float nextAttackTime;
    private float lookAroundBase;
    private Vector3 startPos;
    private Quaternion startRot;
    private bool traversingLink;

    private const int ConeSegments = 16;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.autoTraverseOffMeshLink = false;
        block = new MaterialPropertyBlock();
        cols = GetComponentsInChildren<Collider>();
        rends = GetComponentsInChildren<Renderer>();
        health = maxHealth;
        startPos = transform.position;
        startRot = transform.rotation;
    }

    private void Start()
    {
        FindPlayer();
        if (coneLine != null)
        {
            coneLine.useWorldSpace = true;
            coneLine.loop = true;
            coneLine.widthMultiplier = 0.06f;
            coneLine.positionCount = ConeSegments + 2;
            if (coneMaterial != null) coneLine.sharedMaterial = coneMaterial;
        }
        EnterState(GuardState.Patrol);
    }

    private void FindPlayer()
    {
        if (player == null) player = FindAnyObjectByType<PlayerMotor>();
        if (player != null) playerTf = player.transform;
    }

    public Vector3 Position { get { return transform.position; } }

    // ------------------------------------------------------------------ main loop
    private void Update()
    {
        if (dead) return;
        if (playerTf == null) { FindPlayer(); if (playerTf == null) return; }

        bool sees = CanSeePlayer();
        if (sees) { lastKnownPos = playerTf.position; lastSeenTime = Time.time; }

        UpdateDetection(sees);

        if (!traversingLink)
        {
            switch (State)
            {
                case GuardState.Patrol: DoPatrol(sees); break;
                case GuardState.Alert: DoAlert(sees); break;
                case GuardState.Investigate: DoInvestigate(sees); break;
                case GuardState.Chase: DoChase(sees); break;
                case GuardState.Attack: DoAttack(sees); break;
            }
        }

        HandleOffMeshLink();
        UpdateVisuals();
    }

    // ------------------------------------------------------------------ states
    private void DoPatrol(bool sees)
    {
        if (Detection >= 1f) { EnterState(GuardState.Alert); return; }
        if (waypoints == null || waypoints.Length == 0) return;

        if (waiting)
        {
            if (Time.time >= pauseUntil)
            {
                waiting = false;
                waypointIndex = (waypointIndex + 1) % waypoints.Length;
                agent.SetDestination(waypoints[waypointIndex].position);
            }
            return;
        }
        if (!agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.3f)
        {
            waiting = true;
            pauseUntil = Time.time + waypointPause;
        }
    }

    private void DoAlert(bool sees)
    {
        FaceTarget(playerTf.position, 360f);
        if (Time.time - stateEnterTime >= alertTime)
            EnterState(sees ? GuardState.Chase : GuardState.Investigate);
    }

    private void DoChase(bool sees)
    {
        if (sees || Time.time - lastSeenTime < loseSightTime)
        {
            agent.SetDestination(sees ? playerTf.position : lastKnownPos);
            float d = FlatDistance(playerTf.position);
            if (sees && d <= attackRange) EnterState(GuardState.Attack);
        }
        else
        {
            EnterState(GuardState.Investigate);
        }
    }

    private void DoAttack(bool sees)
    {
        FaceTarget(playerTf.position, 540f);
        float d = FlatDistance(playerTf.position);
        if (d > attackRange + 0.6f || !sees)
        {
            EnterState(GuardState.Chase);
            return;
        }
        if (Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + attackInterval;
            if (playerHealth != null) playerHealth.Subtract(attackDamage);
            flashColor = Color.white;
            flashUntil = Time.time + 0.15f;
        }
    }

    private void DoInvestigate(bool sees)
    {
        if (Detection >= 1f) { EnterState(GuardState.Alert); return; }

        bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.4f;
        if (!arrived) { stateEnterTime = Time.time; lookAroundBase = transform.eulerAngles.y; return; }

        // Look left and right while standing at the last known position.
        float t = Time.time - stateEnterTime;
        float yaw = lookAroundBase + Mathf.Sin(t * 2f) * 60f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (t >= investigateLookTime) EnterState(GuardState.Patrol);
    }

    private void EnterState(GuardState next)
    {
        GuardState prev = State;
        State = next;
        stateEnterTime = Time.time;
        agent.isStopped = false;

        switch (next)
        {
            case GuardState.Patrol:
                agent.speed = patrolSpeed;
                Detection = 0f;
                waiting = false;
                if (waypoints != null && waypoints.Length > 0)
                    agent.SetDestination(waypoints[waypointIndex % waypoints.Length].position);
                stateColor = new Color(0.2f, 0.8f, 0.3f);
                break;
            case GuardState.Alert:
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                stateColor = new Color(1f, 0.9f, 0.1f);
                break;
            case GuardState.Investigate:
                agent.speed = patrolSpeed * 1.3f;
                agent.SetDestination(lastKnownPos);
                lookAroundBase = transform.eulerAngles.y;
                stateColor = new Color(1f, 0.55f, 0.1f);
                break;
            case GuardState.Chase:
                agent.speed = chaseSpeed;
                stateColor = new Color(0.95f, 0.15f, 0.1f);
                break;
            case GuardState.Attack:
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
                nextAttackTime = Time.time + 0.4f;
                stateColor = new Color(0.5f, 0f, 0f);
                break;
        }
        if (prev != next)
            Debug.Log("[Guard " + name + "] " + prev + " -> " + next);
    }

    // ------------------------------------------------------------------ detection
    private Vector3 EyePos { get { return transform.position + Vector3.up * eyeHeight; } }

    private float CurrentViewDistance()
    {
        float d = viewDistance;
        if (player != null && player.IsCrouching) d *= crouchViewMultiplier;
        return d;
    }

    private bool CanSeePlayer()
    {
        Vector3 target = playerTf.position + Vector3.up * (player != null && player.IsCrouching ? 0.45f : 0.9f);
        Vector3 to = target - EyePos;
        float dist = to.magnitude;
        if (dist > CurrentViewDistance()) return false;

        Vector3 flat = new Vector3(to.x, 0f, to.z);
        if (flat.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f) return false;

        RaycastHit hit;
        if (Physics.Raycast(EyePos, to / dist, out hit, dist + 0.1f, sightBlockers, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(playerTf) && hit.transform != playerTf) return false;
        }
        return true;
    }

    private void UpdateDetection(bool sees)
    {
        if (State == GuardState.Chase || State == GuardState.Attack || State == GuardState.Alert)
        {
            Detection = sees ? 1f : Mathf.MoveTowards(Detection, 0f, Time.deltaTime / loseSightTime);
            return;
        }
        if (sees) Detection = Mathf.MoveTowards(Detection, 1f, Time.deltaTime / detectTime);
        else Detection = Mathf.MoveTowards(Detection, 0f, Time.deltaTime / (detectTime * 2f));
    }

    // ------------------------------------------------------------------ off-mesh link jump
    private void HandleOffMeshLink()
    {
        if (!agent.isOnOffMeshLink || traversingLink) return;
        StartCoroutine(JumpAcross());
    }

    private System.Collections.IEnumerator JumpAcross()
    {
        traversingLink = true;
        OffMeshLinkData data = agent.currentOffMeshLinkData;
        Vector3 a = transform.position;
        Vector3 b = data.endPos + Vector3.up * agent.baseOffset;
        float duration = Mathf.Max(0.35f, Vector3.Distance(a, b) / 4f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            Vector3 p = Vector3.Lerp(a, b, t);
            p.y += Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 1.0f;
            transform.position = p;
            Vector3 dir = b - a; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(dir);
            yield return null;
        }
        agent.CompleteOffMeshLink();
        traversingLink = false;
    }

    // ------------------------------------------------------------------ helpers
    private float FlatDistance(Vector3 p)
    {
        Vector3 d = p - transform.position; d.y = 0f; return d.magnitude;
    }

    private void FaceTarget(Vector3 p, float degPerSec)
    {
        Vector3 d = p - transform.position; d.y = 0f;
        if (d.sqrMagnitude < 0.001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), degPerSec * Time.deltaTime);
    }

    // ------------------------------------------------------------------ damage (spell)
    public bool TakeHit(float damage, Color hitFlash)
    {
        if (dead) return false;
        health -= damage;
        flashColor = hitFlash;
        flashUntil = Time.time + 0.15f;
        if (health <= 0f) { Die(); return true; }

        // Getting hit alerts the guard to where the player is.
        if (playerTf != null) { lastKnownPos = playerTf.position; lastSeenTime = Time.time; }
        if (State == GuardState.Patrol || State == GuardState.Investigate) { Detection = 1f; EnterState(GuardState.Alert); }
        return false;
    }

    private void Die()
    {
        dead = true;
        agent.enabled = false;
        foreach (var c in cols) c.enabled = false;
        foreach (var r in rends) r.enabled = false;
        if (coneLine != null) coneLine.enabled = false;
        if (defeatedCount != null) defeatedCount.value += 1f;
        if (onDefeated != null) onDefeated.Raise();
        Debug.Log("[Guard " + name + "] defeated");
        Invoke(nameof(Respawn), respawnDelay);
    }

    private void Respawn() { ResetGuard(); }

    /// <summary>Puts the guard back at its start, calm and at full health.</summary>
    public void ResetGuard()
    {
        CancelInvoke();
        StopAllCoroutines();
        traversingLink = false;
        dead = false;
        health = maxHealth;
        agent.enabled = false;
        transform.SetPositionAndRotation(startPos, startRot);
        agent.enabled = true;
        agent.Warp(startPos);
        foreach (var c in cols) c.enabled = true;
        foreach (var r in rends) r.enabled = true;
        if (coneLine != null) coneLine.enabled = true;
        Detection = 0f;
        waypointIndex = 0;
        EnterState(GuardState.Patrol);
    }

    // ------------------------------------------------------------------ visual telegraphing
    private void UpdateVisuals()
    {
        if (bodyRenderer != null)
        {
            float f = Mathf.Clamp01((flashUntil - Time.time) / 0.15f);
            bodyRenderer.GetPropertyBlock(block);
            block.SetColor(BaseColorId, Color.Lerp(stateColor, flashColor, f));
            bodyRenderer.SetPropertyBlock(block);
        }

        if (stateLabel != null)
        {
            switch (State)
            {
                case GuardState.Patrol: stateLabel.text = Detection > 0.05f ? "..." : "PATROL"; break;
                case GuardState.Alert: stateLabel.text = "! ALERT"; break;
                case GuardState.Investigate: stateLabel.text = "? INVESTIGATE"; break;
                case GuardState.Chase: stateLabel.text = "!! CHASE"; break;
                case GuardState.Attack: stateLabel.text = "ATTACK"; break;
            }
            stateLabel.color = stateColor;
        }
        if (detectionMeter != null)
        {
            detectionMeter.value = Detection;
            Image fill = detectionMeter.fillRect != null ? detectionMeter.fillRect.GetComponent<Image>() : null;
            if (fill != null) fill.color = Color.Lerp(Color.yellow, Color.red, Detection);
        }
        if (labelRoot != null && Camera.main != null)
            labelRoot.rotation = Quaternion.LookRotation(labelRoot.position - Camera.main.transform.position);

        UpdateCone();
    }

    private void UpdateCone()
    {
        if (coneLine == null) return;
        Color c = stateColor; c.a = 1f;
        coneLine.startColor = c; coneLine.endColor = c;

        Vector3 eye = EyePos;
        float range = CurrentViewDistance();
        coneLine.SetPosition(0, eye + Vector3.down * 0.5f);
        for (int i = 0; i <= ConeSegments; i++)
        {
            float a = -viewAngle * 0.5f + viewAngle * i / ConeSegments;
            Vector3 dir = Quaternion.AngleAxis(a, Vector3.up) * transform.forward;
            Vector3 end = eye + dir * range;
            RaycastHit hit;
            if (Physics.Raycast(eye, dir, out hit, range, sightBlockers, QueryTriggerInteraction.Ignore)
                && !(playerTf != null && hit.transform.IsChildOf(playerTf)))
                end = hit.point;
            end.y = transform.position.y + 0.15f;
            coneLine.SetPosition(i + 1, end);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Vector3 eye = transform.position + Vector3.up * eyeHeight;
        Vector3 l = Quaternion.AngleAxis(-viewAngle * 0.5f, Vector3.up) * transform.forward;
        Vector3 r = Quaternion.AngleAxis(viewAngle * 0.5f, Vector3.up) * transform.forward;
        Gizmos.DrawLine(eye, eye + l * viewDistance);
        Gizmos.DrawLine(eye, eye + r * viewDistance);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
        if (waypoints != null)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
                if (waypoints[i] != null)
                {
                    Gizmos.DrawWireSphere(waypoints[i].position, 0.3f);
                    Transform n = waypoints[(i + 1) % waypoints.Length];
                    if (n != null) Gizmos.DrawLine(waypoints[i].position, n.position);
                }
        }
    }
}
