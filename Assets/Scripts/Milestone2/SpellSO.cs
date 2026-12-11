using UnityEngine;

/// <summary>
/// All tunable numbers for the hero mechanic live here, so a designer can change how the
/// spell feels in the Inspector without touching any C# script.
/// </summary>
[CreateAssetMenu(fileName = "NewSpell", menuName = "Milestone2/Spell")]
public class SpellSO : ScriptableObject
{
    [Header("Identity")]
    public string spellName = "Arcane Burst";

    [Header("Hit area (OverlapSphere in front of the caster)")]
    public float damage = 25f;
    public float radius = 2.6f;
    [Tooltip("How far in front of the caster the burst is centred.")]
    public float castDistance = 2.4f;
    [Tooltip("How high above the caster's feet the burst is centred.")]
    public float heightOffset = 1f;

    [Header("Cost and timing")]
    public float cooldown = 0.9f;
    public float energyCost = 20f;
    public float energyRegenPerSecond = 12f;
    [Tooltip("Hits inside this window (seconds) keep the combo counter going.")]
    public float comboWindow = 1.6f;

    [Header("Audio variation (random pitch and volume per cast, so it does not get tiring)")]
    public Vector2 castPitchRange = new Vector2(0.9f, 1.15f);
    public Vector2 castVolumeRange = new Vector2(0.7f, 1f);
    public Vector2 hitPitchRange = new Vector2(0.85f, 1.2f);
    public Vector2 hitVolumeRange = new Vector2(0.6f, 1f);
    [Tooltip("Optional. Leave empty to use the generated sound.")]
    public AudioClip castClipOverride;
    [Tooltip("Optional. Leave empty to use the generated sound.")]
    public AudioClip hitClipOverride;

    [Header("Particle burst")]
    public Color burstColor = new Color(0.45f, 0.85f, 1f, 1f);
    public Color hitFlashColor = Color.white;
    public int burstParticles = 45;
    public float burstSpeed = 5f;
    public float burstSize = 0.35f;
    public float burstLifetime = 0.6f;
}
