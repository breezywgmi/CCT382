using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class DamageTrigger : MonoBehaviour
{
    [SerializeField] private HealthSO health;
    [SerializeField] private float damage = 10f;
    [SerializeField] private float cooldownSeconds = 1f;

    // Wire this in the Inspector (e.g. to a UI text update or a screen flash)
    public UnityEvent onTriggered;

    private float lastTriggerTime = -999f;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player")) return;

        // CharacterControllers can re-enter a trigger many times in a row; ignore repeats
        if (Time.time - lastTriggerTime < cooldownSeconds) return;
        lastTriggerTime = Time.time;

        Debug.Log("[DamageTrigger] Player entered trigger, firing event");
        health.Subtract(damage);
        onTriggered?.Invoke();
    }
}
