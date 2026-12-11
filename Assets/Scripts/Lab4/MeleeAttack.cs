using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

/// <summary>
/// Lab 4: melee attack using Physics.OverlapSphere.
/// Press Left Mouse (or F) to swing. An invisible sphere is checked in front of the
/// player, only against colliders on Target Layer. The name of every object hit is
/// logged to the Console. Reads input itself, so it is independent of the movement scripts.
///
/// Debug visuals:
///  - OnDrawGizmos draws the hitbox in the Scene view (green idle, red on swing).
///  - Three red rings also flash in the GAME view on each swing, and anything hit
///    flashes red, so you can see it working without any Gizmos settings.
/// </summary>
public class MeleeAttack : MonoBehaviour
{
    [Header("Hitbox")]
    [Tooltip("How far in front of the player the hitbox is centered.")]
    public float forwardOffset = 1.2f;
    [Tooltip("How high above the player's pivot (feet) the hitbox is centered.")]
    public float heightOffset = 1.0f;
    public float radius = 1.0f;
    [Tooltip("Only objects on this layer can be hit.")]
    public LayerMask targetLayer;

    [Header("Timing")]
    public float cooldown = 0.4f;
    [Tooltip("How long the hitbox flashes after a swing.")]
    public float gizmoFlashTime = 0.25f;

    [Header("Runtime visuals (visible in the Game view)")]
    public bool showRuntimeHitbox = true;
    public Color swingColor = Color.red;

    private float nextAttackTime;
    private float flashUntil;
    private Collider[] lastHits = new Collider[0];
    private readonly Collider[] hitBuffer = new Collider[16];

    private GameObject ringRoot;
    private readonly List<Renderer> tinted = new List<Renderer>();
    private MaterialPropertyBlock tintBlock;

    private Vector3 HitboxCenter
    {
        get { return transform.position + transform.forward * forwardOffset + Vector3.up * heightOffset; }
    }

    private void Awake()
    {
        tintBlock = new MaterialPropertyBlock();
        tintBlock.SetColor("_BaseColor", swingColor);
        tintBlock.SetColor("_Color", swingColor);
        BuildRings();
    }

    private void Update()
    {
        bool pressed =
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame);

        if (pressed && Time.time >= nextAttackTime)
        {
            nextAttackTime = Time.time + cooldown;
            Attack();
        }

        bool flashing = Time.time < flashUntil;
        if (ringRoot != null)
        {
            ringRoot.SetActive(showRuntimeHitbox && flashing);
            if (flashing) ringRoot.transform.position = HitboxCenter;
        }

        if (!flashing && tinted.Count > 0)
        {
            foreach (Renderer r in tinted)
                if (r != null) r.SetPropertyBlock(null);
            tinted.Clear();
        }
    }

    private void Attack()
    {
        int count = Physics.OverlapSphereNonAlloc(HitboxCenter, radius, hitBuffer, targetLayer);
        lastHits = new Collider[count];
        System.Array.Copy(hitBuffer, lastHits, count);
        flashUntil = Time.time + gizmoFlashTime;

        if (count == 0)
        {
            Debug.Log("[MeleeAttack] Swing hit nothing.");
            return;
        }

        foreach (Collider hit in lastHits)
        {
            Debug.Log("[MeleeAttack] Hit: " + hit.gameObject.name, hit.gameObject);
            Renderer r = hit.GetComponentInChildren<Renderer>();
            if (r != null) { r.SetPropertyBlock(tintBlock); tinted.Add(r); }
        }
    }

    private void BuildRings()
    {
        ringRoot = new GameObject("MeleeHitboxVisual");
        ringRoot.transform.SetParent(transform, false);
        Material mat = new Material(Shader.Find("Sprites/Default"));
        for (int plane = 0; plane < 3; plane++)
        {
            GameObject go = new GameObject("Ring" + plane);
            go.transform.SetParent(ringRoot.transform, false);
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.material = mat;
            lr.startColor = lr.endColor = swingColor;
            lr.startWidth = lr.endWidth = 0.05f;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            const int N = 48;
            lr.positionCount = N;
            for (int i = 0; i < N; i++)
            {
                float a = (i / (float)N) * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * radius, y = Mathf.Sin(a) * radius;
                Vector3 p = plane == 0 ? new Vector3(x, 0, y) : plane == 1 ? new Vector3(x, y, 0) : new Vector3(0, x, y);
                lr.SetPosition(i, p);
            }
        }
        ringRoot.SetActive(false);
    }

    // OnDrawGizmos (not ...Selected) so the hitbox is always visible in the Scene view while debugging.
    private void OnDrawGizmos()
    {
        bool flashing = Application.isPlaying && Time.time < flashUntil;
        Gizmos.color = flashing ? Color.red : Color.green;
        Gizmos.DrawWireSphere(HitboxCenter, radius);

        if (!flashing) return;
        Gizmos.color = Color.yellow;
        foreach (Collider hit in lastHits)
        {
            if (hit != null) Gizmos.DrawWireCube(hit.bounds.center, hit.bounds.size);
        }
    }
}
