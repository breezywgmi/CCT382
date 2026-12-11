using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows spell state on screen: an energy bar, a cooldown bar, a combo counter and a defeated counter.
/// It never references the SpellCaster. It listens to GameEventSOs and reads FloatVariableSOs.
/// </summary>
public class SpellHUD : MonoBehaviour
{
    [Header("Shared values")]
    public FloatVariableSO energy;
    public FloatVariableSO maxEnergy;
    public FloatVariableSO cooldownFill;
    public FloatVariableSO comboCount;
    public FloatVariableSO defeatedCount;

    [Header("Events to listen to")]
    public GameEventSO onEnergyChanged;
    public GameEventSO onCooldownChanged;
    public GameEventSO onComboChanged;
    public GameEventSO onDefeated;

    [Header("UI elements")]
    public Slider energySlider;
    public Slider cooldownSlider;
    public Text comboText;
    public Text defeatedText;

    private void OnEnable()
    {
        if (onEnergyChanged != null) onEnergyChanged.RegisterListener(UpdateEnergy);
        if (onCooldownChanged != null) onCooldownChanged.RegisterListener(UpdateCooldown);
        if (onComboChanged != null) onComboChanged.RegisterListener(UpdateTexts);
        if (onDefeated != null) onDefeated.RegisterListener(UpdateTexts);
        UpdateEnergy(); UpdateCooldown(); UpdateTexts();
    }

    private void OnDisable()
    {
        if (onEnergyChanged != null) onEnergyChanged.UnregisterListener(UpdateEnergy);
        if (onCooldownChanged != null) onCooldownChanged.UnregisterListener(UpdateCooldown);
        if (onComboChanged != null) onComboChanged.UnregisterListener(UpdateTexts);
        if (onDefeated != null) onDefeated.UnregisterListener(UpdateTexts);
    }

    private void UpdateEnergy()
    {
        if (energySlider == null || energy == null || maxEnergy == null || maxEnergy.value <= 0f) return;
        energySlider.value = energy.value / maxEnergy.value;
    }

    private void UpdateCooldown()
    {
        if (cooldownSlider == null || cooldownFill == null) return;
        cooldownSlider.value = cooldownFill.value;
    }

    private void UpdateTexts()
    {
        if (comboText != null && comboCount != null)
            comboText.text = comboCount.value > 0f ? "Combo x" + Mathf.RoundToInt(comboCount.value) : "";
        if (defeatedText != null && defeatedCount != null)
            defeatedText.text = "Defeated: " + Mathf.RoundToInt(defeatedCount.value);
    }
}
