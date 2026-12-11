using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The hero mechanic: "Arcane Burst". Press Right Mouse, E, or the gamepad west button to cast a
/// burst in front of the player. Costs energy, has a cooldown, and hurts TargetDummies in range.
/// All numbers come from the SpellSO. State is shared through ScriptableObjects and announced
/// through GameEventSOs, so this script never references the HUD.
/// </summary>
public class SpellCaster : MonoBehaviour
{
    [Header("Data")]
    public SpellSO spell;

    [Header("Shared values")]
    public FloatVariableSO energy;
    public FloatVariableSO maxEnergy;
    public FloatVariableSO cooldownFill;
    public FloatVariableSO comboCount;
    public FloatVariableSO defeatedCount;

    [Header("Events to raise")]
    public GameEventSO onEnergyChanged;
    public GameEventSO onCooldownChanged;
    public GameEventSO onComboChanged;
    public GameEventSO onSpellCast;

    [Header("Targets and visuals")]
    public LayerMask targetLayer;
    public Material burstMaterial;

    private InputAction castAction;
    private AudioSource castSource;
    private AudioSource hitSource;
    private AudioClip castClip, hitClip, defeatClip, fizzleClip;
    private readonly Collider[] hitBuffer = new Collider[32];

    private float nextCastTime;
    private float comboExpires;
    private float lastFill = -1f;

    private Vector3 BurstCenter
    {
        get { return transform.position + transform.forward * spell.castDistance + Vector3.up * spell.heightOffset; }
    }

    private void Awake()
    {
        castAction = new InputAction("Cast", InputActionType.Button);
        castAction.AddBinding("<Mouse>/rightButton");
        castAction.AddBinding("<Keyboard>/e");
        castAction.AddBinding("<Gamepad>/buttonWest");

        castSource = gameObject.AddComponent<AudioSource>();
        hitSource = gameObject.AddComponent<AudioSource>();
        castSource.playOnAwake = hitSource.playOnAwake = false;
        castSource.spatialBlend = hitSource.spatialBlend = 0f;

        castClip = ProceduralAudio.Cast();
        hitClip = ProceduralAudio.Hit();
        defeatClip = ProceduralAudio.Defeat();
        fizzleClip = ProceduralAudio.Fizzle();
    }

    private void OnEnable() { castAction.Enable(); }
    private void OnDisable() { castAction.Disable(); }

    private void Start()
    {
        if (spell == null) { Debug.LogError(name + ": assign a SpellSO to SpellCaster."); enabled = false; return; }
        if (energy != null && maxEnergy != null) energy.value = maxEnergy.value;
        if (cooldownFill != null) cooldownFill.value = 1f;
        if (comboCount != null) comboCount.value = 0f;
        if (defeatedCount != null) defeatedCount.value = 0f;
        Raise(onEnergyChanged); Raise(onCooldownChanged); Raise(onComboChanged);
    }

    private void Update()
    {
        RegenerateEnergy();
        UpdateCooldown();
        UpdateComboTimeout();

        if (castAction.WasPressedThisFrame()) TryCast();
    }

    private void RegenerateEnergy()
    {
        if (energy == null || maxEnergy == null || energy.value >= maxEnergy.value) return;
        energy.value = Mathf.Min(maxEnergy.value, energy.value + spell.energyRegenPerSecond * Time.deltaTime);
        Raise(onEnergyChanged);
    }

    private void UpdateCooldown()
    {
        if (cooldownFill == null) return;
        float remaining = Mathf.Max(0f, nextCastTime - Time.time);
        float fill = spell.cooldown > 0f ? 1f - remaining / spell.cooldown : 1f;
        if (Mathf.Approximately(fill, lastFill)) return;
        lastFill = fill;
        cooldownFill.value = fill;
        Raise(onCooldownChanged);
    }

    private void UpdateComboTimeout()
    {
        if (comboCount == null || comboCount.value <= 0f || Time.time <= comboExpires) return;
        comboCount.value = 0f;
        Raise(onComboChanged);
    }

    public void TryCast()
    {
        if (Time.time < nextCastTime) return;

        if (energy != null && energy.value < spell.energyCost)
        {
            castSource.pitch = 1f;
            castSource.PlayOneShot(fizzleClip, 0.6f);
            return;
        }

        if (energy != null) { energy.value -= spell.energyCost; Raise(onEnergyChanged); }
        nextCastTime = Time.time + spell.cooldown;

        Vector3 center = BurstCenter;
        PlayVaried(castSource, spell.castClipOverride != null ? spell.castClipOverride : castClip,
                   spell.castPitchRange, spell.castVolumeRange);
        SpawnBurst(center, 1f, spell.burstColor, spell.burstParticles);

        int count = Physics.OverlapSphereNonAlloc(center, spell.radius, hitBuffer, targetLayer);
        int dummiesHit = 0;
        bool anyDefeated = false;
        for (int i = 0; i < count; i++)
        {
            TargetDummy dummy = hitBuffer[i].GetComponentInParent<TargetDummy>();
            if (dummy == null) continue;
            dummiesHit++;
            if (dummy.TakeHit(spell.damage, spell.hitFlashColor))
            {
                anyDefeated = true;
                SpawnBurst(dummy.transform.position + Vector3.up, 1.6f, spell.hitFlashColor, spell.burstParticles * 2);
            }
        }

        if (dummiesHit > 0)
        {
            PlayVaried(hitSource, spell.hitClipOverride != null ? spell.hitClipOverride : hitClip,
                       spell.hitPitchRange, spell.hitVolumeRange);
            if (anyDefeated) hitSource.PlayOneShot(defeatClip, 0.7f);

            if (comboCount != null)
            {
                comboCount.value += dummiesHit;
                comboExpires = Time.time + spell.comboWindow;
                Raise(onComboChanged);
            }
        }
        Raise(onSpellCast);
    }

    // PlayOneShot ignores per-call pitch, so set the source's pitch first, then play.
    private static void PlayVaried(AudioSource source, AudioClip clip, Vector2 pitch, Vector2 volume)
    {
        source.pitch = Random.Range(pitch.x, pitch.y);
        source.PlayOneShot(clip, Random.Range(volume.x, volume.y));
    }

    private void SpawnBurst(Vector3 position, float scale, Color color, int particleCount)
    {
        GameObject go = new GameObject("SpellBurst");
        go.transform.position = position;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = spell.burstLifetime;
        main.startSpeed = new ParticleSystem.MinMaxCurve(spell.burstSpeed * 0.5f * scale, spell.burstSpeed * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(spell.burstSize * 0.5f, spell.burstSize);
        main.startColor = color;
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(16, particleCount * 2);

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)particleCount) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;

        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Billboard;
        if (burstMaterial != null) r.sharedMaterial = burstMaterial;

        ps.Play();
        Destroy(go, spell.burstLifetime + 1f);
    }

    private static void Raise(GameEventSO e) { if (e != null) e.Raise(); }

    // Shows the exact sphere the cast checks, in the Scene view (Week 6 debugging habit).
    private void OnDrawGizmosSelected()
    {
        if (spell == null) return;
        Gizmos.color = new Color(0.4f, 0.8f, 1f, 1f);
        Gizmos.DrawWireSphere(BurstCenter, spell.radius);
    }
}
