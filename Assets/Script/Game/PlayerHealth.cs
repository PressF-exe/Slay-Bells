using UnityEngine;
using UnityEngine.Events;

public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth Instance;

    [Header("HP")]
    public float maxHp = 100f;
    public float currentHp = 100f;
    public UnityEvent onDamaged;
    public UnityEvent onDeath;

    [Header("Паника")]
    [Range(0f, 1f)] public float panic = 0f;
    public float panicRiseSpeed = 0.35f;
    public float panicFallSpeed = 0.2f;
    public float dangerDistance = 10f;

    [Header("Баффы")]
    public float panicRiseMultiplier = 1f;

    public bool IsDead { get; private set; }

    private EnemyAI[] enemies;
    private PlayerController controller;
    private float panicBuffUntil;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        currentHp = maxHp;
        enemies = FindObjectsByType<EnemyAI>();
        controller = GetComponent<PlayerController>();
    }

    private void Update()
    {
        if (IsDead) return;

        bool inDanger = false;
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy == null) continue;
            if (enemy.CurrentState == EnemyState.Chase || enemy.CurrentState == EnemyState.Suspicious)
            {
                if (Vector3.Distance(transform.position, enemy.transform.position) <= dangerDistance)
                {
                    inDanger = true;
                    break;
                }
            }
        }

        float rise = panicRiseSpeed * (Time.time < panicBuffUntil ? panicRiseMultiplier : 1f);
        panic = Mathf.Clamp01(panic + (inDanger ? rise : -panicFallSpeed) * Time.deltaTime);
    }

    public void HealPercent(float percent)
    {
        if (IsDead) return;
        currentHp = Mathf.Min(maxHp, currentHp + maxHp * percent);
        onDamaged?.Invoke();
    }

    public void ApplyPanicSlow(float multiplier, float duration)
    {
        panicRiseMultiplier = multiplier;
        panicBuffUntil = Time.time + duration;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;
        currentHp = Mathf.Max(0f, currentHp - amount);
        onDamaged?.Invoke();
        if (currentHp <= 0f) Die();
    }

    public void TakePercentDamage(float percent)
    {
        if (IsDead) return;
        TakeDamage(maxHp * percent);
    }

    public void KillInstant()
    {
        if (IsDead) return;
        currentHp = 0f;
        Die();
    }

    private void Die()
    {
        if (IsDead) return;
        IsDead = true;
        onDeath?.Invoke();
        if (controller != null) controller.enabled = false;
        Debug.Log("Игрок умер");
    }
}