using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyRetreat : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform player;
    public Animator animator;

    [Header("Зрение")]
    public float viewDistance = 12f;
    public float viewAngle = 70f;
    public LayerMask obstacleMask = 1;

    [Header("Анимация замирания")]
    public string waitTrigger = "FatherWait";

    private NavMeshAgent agent;
    private EnemyAI enemyAI;
    private bool frozen;
    private bool aiWasEnabled;

    private void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (animator == null)
            animator = GetComponent<Animator>();
        agent = GetComponent<NavMeshAgent>();
        enemyAI = GetComponent<EnemyAI>();
        aiWasEnabled = enemyAI != null && enemyAI.enabled;
    }

    private void Update()
    {
        if (player == null || agent == null) return;

        bool hasGun = GunController.Instance != null && GunController.Instance.HasGun;
        bool seesPlayer = hasGun && CanSeePlayer();

        if (frozen)
        {
            if (!seesPlayer)
            {
                frozen = false;
                PlayWait(false);
                if (enemyAI != null) enemyAI.enabled = aiWasEnabled;
                if (agent.isOnNavMesh) agent.isStopped = false;
            }
            return;
        }

        if (seesPlayer)
            Freeze();
    }

    private bool CanSeePlayer()
    {
        if (player == null) return false;

        Vector3 eye = transform.position + Vector3.up * 1.9f;
        Vector3 target = player.position + Vector3.up * 0.5f;
        Vector3 dir = target - eye;
        Vector3 horizontal = new Vector3(dir.x, 0f, dir.z);

        if (dir.sqrMagnitude > viewDistance * viewDistance)
            return false;

        if (Vector3.Angle(transform.forward, horizontal) > viewAngle)
            return false;

        if (Physics.Linecast(eye, target, obstacleMask, QueryTriggerInteraction.Ignore))
            return false;

        return true;
    }

    private void Freeze()
    {
        frozen = true;

        if (enemyAI != null)
            enemyAI.enabled = false;

        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        PlayWait(true);
    }

    private void PlayWait(bool enable)
    {
        if (animator == null || string.IsNullOrEmpty(waitTrigger)) return;

        if (enable)
        {
            animator.ResetTrigger(waitTrigger);
            animator.SetTrigger(waitTrigger);
        }
        else
        {
            animator.ResetTrigger(waitTrigger);
        }
    }
}