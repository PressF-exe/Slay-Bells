using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class EnemyScreamer : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform player;

    [Header("Пороги")]
    [Range(0f, 1f)] public float lowHpThreshold = 0.2f;
    public float screamDistance = 1.5f;
    public float reactionWindow = 5f;    public float forkDamagePercent = 0.3f;
    public float baffDamagePercent = 0.2f;

    [Header("Остановка после анимации (секунды)")]
    public float forkStopDuration = 20f;
    public float baffStopDuration = 10f;
    public float lowHpStopDuration = 5f;

    [Header("Кнопки")]
    public KeyCode forkKey = KeyCode.E;
    public KeyCode baffKey = KeyCode.Space;

    private bool screaming;
    private float nextScreamTime;

    private NavMeshAgent agent;

    private void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
        agent = GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        if (screaming) return;

        if (player == null || PlayerHealth.Instance == null) return;
        if (PlayerHealth.Instance.IsDead) return;
        if (Time.time < nextScreamTime) return;

        if (Vector3.Distance(transform.position, player.position) > screamDistance) return;

        StartCoroutine(ScreamFlow());
    }

    private IEnumerator ScreamFlow()
    {
        screaming = true;

        if (agent != null && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }

        float hpPercent = PlayerHealth.Instance.currentHp / PlayerHealth.Instance.maxHp;
        bool lowHp = hpPercent < lowHpThreshold;

        if (lowHp)
        {
            ScreamerOverlay.Instance?.PlayLowHp();
            PlayerHealth.Instance.KillInstant();
            yield return new WaitForSeconds(1f);
            StartCoroutine(StopAgentRoutine(lowHpStopDuration));
            EndScream(lowHpStopDuration);
            yield break;
        }

        bool hasFork = Inventory.Instance != null && Inventory.Instance.HasFork;
        bool hasCupBuff = Inventory.Instance != null && Inventory.Instance.UsedCupRecently;

        if (!hasFork && !hasCupBuff)
        {
            ScreamerOverlay.Instance?.PlayLowHp();
            PlayerHealth.Instance.TakePercentDamage(forkDamagePercent);
            yield return new WaitForSeconds(1f);
            StartCoroutine(StopAgentRoutine(lowHpStopDuration));
            EndScream(lowHpStopDuration);
            yield break;
        }

        bool reacted = false;
        ScreamerOverlay.Instance?.ShowFirstFrame(reactionWindow, () => { });

        float endTime = Time.time + reactionWindow;
        while (Time.time < endTime && !reacted)
        {
            if (hasFork && Input.GetKeyDown(forkKey))
            {
                reacted = true;
                ScreamerOverlay.Instance?.PlayFork();
                PlayerHealth.Instance.TakePercentDamage(forkDamagePercent);
                yield return new WaitForSeconds(1f);
                StartCoroutine(StopAgentRoutine(forkStopDuration));
                EndScream(forkStopDuration);
                yield break;
            }
            if (hasCupBuff && Input.GetKeyDown(baffKey))
            {
                reacted = true;
                ScreamerOverlay.Instance?.PlayBaff();
                yield return new WaitForSeconds(1f);
                StartCoroutine(StopAgentRoutine(baffStopDuration));
                EndScream(baffStopDuration);
                yield break;
            }
            yield return null;
        }

        // Не успел — LowHPscream + урон
        ScreamerOverlay.Instance?.PlayLowHp();
        if (hasCupBuff)
            PlayerHealth.Instance.TakePercentDamage(baffDamagePercent);
        else
            PlayerHealth.Instance.TakePercentDamage(forkDamagePercent);

        yield return new WaitForSeconds(1f);
        StartCoroutine(StopAgentRoutine(lowHpStopDuration));
        EndScream(lowHpStopDuration);
    }

    private void EndScream(float stopDuration)
    {
        screaming = false;
        nextScreamTime = Time.time + stopDuration;
    }

    private IEnumerator StopAgentRoutine(float duration)
    {
        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = true;

        yield return new WaitForSeconds(duration);

        if (agent != null && agent.isOnNavMesh)
            agent.isStopped = false;
    }
}