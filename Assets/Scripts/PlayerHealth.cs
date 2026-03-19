using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    public int maxHealth = 100;
    private int currentHealth;

    [Header("Damage Feedback")]
    public Image damageOverlay;
    public float damageOverlayDuration = 0.5f;

    // New: pulse parameters
    public float pulseMinAlpha = 0.3f;
    public float pulseMaxAlpha = 0.6f;
    public float pulseSpeed = 4f; // speed of pulsing

    private float damageOverlayTimer;
    private bool isPulsing = false;

    [Header("Audio Feedback")]
    public AudioSource heartbeatAudio;
    public AudioClip damageSound;

    private FPSController FPSController;

    private bool isDead = false;

    void Start()
    {
        currentHealth = maxHealth;
        FPSController = GetComponent<FPSController>();
        if (damageOverlay != null)
            damageOverlay.color = Color.clear;
    }

    void Update()
    {
        if (damageOverlay == null) return;

        if (isPulsing)
        {
            if (damageOverlayTimer > 0)
            {
                damageOverlayTimer -= Time.deltaTime;

                // Pulse alpha between min and max using sine wave
                float alpha = Mathf.Lerp(pulseMinAlpha, pulseMaxAlpha, (Mathf.Sin(Time.time * pulseSpeed) + 1f) / 2f);

                Color c = damageOverlay.color;
                c = new Color(1f, 0f, 0f, alpha); // solid red with pulsing alpha
                damageOverlay.color = c;
            }
            else
            {
                // Stop pulsing and clear overlay
                isPulsing = false;
                damageOverlay.color = Color.clear;
            }
        }
    }

    public void TakeDamage(int amount)
    {
        if (isDead)
        {
            Debug.Log("Player is already dead, no damage taken.");
            return;
        }

        currentHealth -= amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
        Debug.Log($"Player took {amount} damage, current health: {currentHealth}");

        if (damageSound != null)
            AudioSource.PlayClipAtPoint(damageSound, transform.position);

        if (damageOverlay != null)
        {
            // Start pulsing effect
            damageOverlayTimer = damageOverlayDuration;
            isPulsing = true;
        }

        if (heartbeatAudio != null)
        {
            heartbeatAudio.volume = Mathf.Lerp(0, 1, 1 - (float)currentHealth / maxHealth);
            if (!heartbeatAudio.isPlaying)
                heartbeatAudio.Play();
        }

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;

        if (FPSController != null)
            FPSController.enabled = false;

        Debug.Log("Player has died.");
    }

    public void Heal(int amount)
    {
        if (isDead) return;

        currentHealth += amount;
        currentHealth = Mathf.Clamp(currentHealth, 0, maxHealth);
    }

    public int GetCurrentHealth()
    {
        return currentHealth;
    }
}
