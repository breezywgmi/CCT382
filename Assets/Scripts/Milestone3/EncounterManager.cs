using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Runs the encounter rules: respawns the player at the start when caught or fallen,
/// resets the guards, and shows a message on catch or escape (goal plate).
/// </summary>
public class EncounterManager : MonoBehaviour
{
    public PlayerMotor player;
    public HealthSO playerHealth;
    public Transform startPoint;
    public Transform goalPoint;
    public float goalRadius = 1.8f;
    public float fallY = -2.5f;
    public GuardAI[] guards;
    public Text messageText;
    public float messageTime = 2.5f;

    private HealthTextDisplay healthHud;
    private float shownHealth = -1f;
    private float messageUntil;
    private bool resetting;

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<PlayerMotor>();
        healthHud = FindAnyObjectByType<HealthTextDisplay>();
        if (playerHealth != null) playerHealth.currentHealth = playerHealth.maxHealth;
        ShowMessage("Reach the glowing plate. Use cover. Crouch to be harder to see.", 5f);
    }

    private void Update()
    {
        if (player == null) return;

        // Keep the Lab 3 health text in step with guard damage.
        if (healthHud != null && playerHealth != null && !Mathf.Approximately(playerHealth.currentHealth, shownHealth))
        {
            shownHealth = playerHealth.currentHealth;
            healthHud.Refresh();
        }

        if (playerHealth != null && playerHealth.currentHealth <= 0f)
        {
            Respawn("Caught!");
        }
        else if (player.transform.position.y < fallY)
        {
            Respawn("You fell!");
        }
        else if (goalPoint != null)
        {
            Vector3 d = player.transform.position - goalPoint.position; d.y = 0f;
            if (d.magnitude < goalRadius) Respawn("Escaped! Well done.");
        }

        if (messageText != null && messageUntil > 0f && Time.time > messageUntil)
        {
            messageText.text = "";
            messageUntil = 0f;
        }
    }

    private void Respawn(string message)
    {
        if (resetting) return;
        resetting = true;
        Debug.Log("[Encounter] " + message);
        player.Teleport(startPoint.position, startPoint.rotation);
        if (playerHealth != null) playerHealth.currentHealth = playerHealth.maxHealth;
        if (guards != null)
            foreach (var g in guards) if (g != null) g.ResetGuard();
        ShowMessage(message, messageTime);
        Invoke(nameof(Unlock), 0.5f);
    }

    private void Unlock() { resetting = false; }

    private void ShowMessage(string m, float seconds)
    {
        if (messageText == null) return;
        messageText.text = m;
        messageUntil = Time.time + seconds;
    }
}
