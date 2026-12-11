using UnityEngine;

/// <summary>
/// A practice target. Flashes and squashes when hit, disappears when its health runs out,
/// and comes back after a short delay. Reports defeats through shared ScriptableObjects.
/// </summary>
public class TargetDummy : MonoBehaviour, IDamageable
{
    public float maxHealth = 100f;
    public float flashTime = 0.15f;
    public float respawnDelay = 3f;

    [Header("Shared data (assigned by the setup menu)")]
    public FloatVariableSO defeatedCount;
    public GameEventSO onDefeated;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

    private float health;
    private Renderer rend;
    private Collider col;
    private MaterialPropertyBlock block;
    private Color baseColor = Color.white;
    private Color flashColor = Color.white;
    private Vector3 baseScale;
    private float flashUntil;
    private float punch;
    private bool dead;

    private void Awake()
    {
        rend = GetComponentInChildren<Renderer>();
        col = GetComponent<Collider>();
        block = new MaterialPropertyBlock();
        baseScale = transform.localScale;
        health = maxHealth;
        if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty(BaseColorId))
            baseColor = rend.sharedMaterial.GetColor(BaseColorId);
    }

    private void Update()
    {
        if (dead || rend == null) return;

        float flash = Mathf.Clamp01((flashUntil - Time.time) / flashTime);
        block.SetColor(BaseColorId, Color.Lerp(baseColor, flashColor, flash));
        rend.SetPropertyBlock(block);

        punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 5f);
        transform.localScale = new Vector3(
            baseScale.x * (1f + 0.2f * punch),
            baseScale.y * (1f - 0.25f * punch),
            baseScale.z * (1f + 0.2f * punch));
    }

    public Vector3 Position { get { return transform.position; } }

    /// <summary>Returns true if this hit defeated the dummy.</summary>
    public bool TakeHit(float damage, Color hitFlash)
    {
        if (dead) return false;

        health -= damage;
        flashColor = hitFlash;
        flashUntil = Time.time + flashTime;
        punch = 1f;

        if (health > 0f) return false;

        dead = true;
        if (col != null) col.enabled = false;
        if (rend != null) rend.enabled = false;
        if (defeatedCount != null) defeatedCount.value += 1f;
        if (onDefeated != null) onDefeated.Raise();
        Invoke(nameof(Respawn), respawnDelay);
        return true;
    }

    private void Respawn()
    {
        health = maxHealth;
        dead = false;
        transform.localScale = baseScale;
        if (col != null) col.enabled = true;
        if (rend != null) rend.enabled = true;
    }
}
