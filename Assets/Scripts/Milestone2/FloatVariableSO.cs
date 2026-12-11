using UnityEngine;

/// <summary>
/// Week 8 pattern: a ScriptableObject that holds ONE number and nothing else.
/// Any script can read it; the HUD and the spell caster share it without referencing each other.
/// </summary>
[CreateAssetMenu(fileName = "FloatVariable", menuName = "Milestone2/Float Variable")]
public class FloatVariableSO : ScriptableObject
{
    [Tooltip("Value this variable resets to every time you press Play.")]
    public float initialValue = 0f;
    public float value;

    // SO values otherwise persist in the Editor between Play sessions.
    private void OnEnable()
    {
        value = initialValue;
    }
}
