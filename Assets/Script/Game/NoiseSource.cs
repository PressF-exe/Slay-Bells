using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class NoiseSource : MonoBehaviour
{
    [Header("Шум")]
    public float noiseRadius = 8f;
    public float noiseInterval = 0.5f;
    public float minSpeedToNoise = 0.5f;

    private float timer = 0f;
    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    public void OnThrown()
    {
        enabled = true;
        timer = 0f;
        MakeNoise();
    }

    void Update()
    {
        if (rb.linearVelocity.sqrMagnitude < minSpeedToNoise * minSpeedToNoise)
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
        if (isActiveAndEnabled && collision.relativeVelocity.sqrMagnitude >= minSpeedToNoise * minSpeedToNoise)
            MakeNoise();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, noiseRadius);
    }
}