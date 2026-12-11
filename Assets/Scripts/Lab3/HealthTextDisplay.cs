using UnityEngine;
using TMPro;

// Optional helper: the 'something simple and visible' for the UnityEvent.
public class HealthTextDisplay : MonoBehaviour
{
    [SerializeField] private HealthSO health;
    [SerializeField] private TMP_Text label;

    public void Refresh()
    {
        label.text = $"Health: {health.currentHealth}";
    }
}
