using UnityEngine;
using UnityEngine.Events;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance;

    [Header("HP")]
    public float maxHealth = 100f;
    public float currentHealth = 100f;

    [Header("Паника")]
    [Range(0f, 1f)] public float panic = 0f;
    public float panicRiseRate = 0.35f;
    public float panicFallRate = 0.15f;

    [Header("Урон от врага")]
    public float damagePerSecondInChase = 5f;
    public float damageOnTouch = 15f;
    public float touchCooldown = 1f;

    [Header("Респаун")]
    public Vector3 respawnPosition;
    public UnityEvent onDeath;

    private float lastTouchTime = -99f;

    public float Health01 => maxHealth > 0f ? currentHealth / maxHealth : 0f;
    public bool IsDead => currentHealth <= 0f;
    public float Panic
    {
        get => panic;
        set => panic = Mathf.Clamp01(value);
    }

    private void Awake()
    {
        Instance = this;
        currentHealth = maxHealth;
        respawnPosition = transform.position;
    }

    private void Update()
    {
        UpdatePanic(Time.deltaTime);
        UpdateChaseDamage(Time.deltaTime);
    }

    private void UpdatePanic(float dt)
    {
        EnemyAI enemy = FindAnyObjectByType<EnemyAI>();
        bool chased = enemy != null && enemy.CurrentState == EnemyState.Chase;

        if (chased)
            panic = Mathf.MoveTowards(panic, 1f, panicRiseRate * dt);
        else
            panic = Mathf.MoveTowards(panic, 0f, panicFallRate * dt);
    }

    private void UpdateChaseDamage(float dt)
    {
        EnemyAI enemy = FindAnyObjectByType<EnemyAI>();
        if (enemy != null && enemy.CurrentState == EnemyState.Chase)
        {
            float dist = Vector3.Distance(transform.position, enemy.transform.position);
            if (dist < 3f)
                TakeDamage(damagePerSecondInChase * dt);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.GetComponentInParent<EnemyAI>() != null && Time.time - lastTouchTime > touchCooldown)
        {
            lastTouchTime = Time.time;
            TakeDamage(damageOnTouch);
        }
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        currentHealth = Mathf.Max(0f, currentHealth - amount);
        if (currentHealth <= 0f)
            Die();
    }

    public void Heal(float amount)
    {
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
    }

    private void Die()
    {
        onDeath?.Invoke();
        var controller = GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        transform.position = respawnPosition;
        if (controller != null) controller.enabled = true;
        currentHealth = maxHealth;
        panic = 0f;
    }
}