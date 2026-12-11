using UnityEngine;

[CreateAssetMenu(fileName = "HealthSO", menuName = "Lab/HealthSO")]
public class HealthSO : ScriptableObject
{
    public float maxHealth = 100f;
    public float currentHealth;

    // Resets the value each time you press Play (SO values otherwise persist in the Editor)
    private void OnEnable()
    {
        currentHealth = maxHealth;
    }

    public void Subtract(float amount)
    {
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        Debug.Log($"[HealthSO] Subtract({amount}) -> currentHealth = {currentHealth}");
    }
}
