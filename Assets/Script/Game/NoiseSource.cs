using UnityEngine;

public class NoiseSource : MonoBehaviour
{
    [Header("Шум")]
    public float noiseRadius = 8f;
    public float noiseInterval = 0.5f;
    public float minSpeedToNoise = 0.5f;

    private float timer = 0f;
    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
    }

    void OnEnable()
    {
        MakeNoise();
        timer = 0f;
    }

    void Update()
    {
        if (rb != null && rb.linearVelocity.magnitude < minSpeedToNoise)
            return;

        timer += Time.deltaTime;
        if (timer >= noiseInterval)
        {
            timer = 0f;
            MakeNoise();
        }
    }

    void MakeNoise()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, noiseRadius);
        foreach (Collider hit in hits)
        {
            EnemyAI enemy = hit.GetComponentInParent<EnemyAI>();
            if (enemy != null)
            {
                enemy.HearNoise(transform.position);
            }
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        // При ударе о пол — громкий шум
        MakeNoise();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, noiseRadius);
    }
}