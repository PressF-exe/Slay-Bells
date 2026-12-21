using UnityEngine;

public enum EnemyState
{
    Patrol,
    Suspicious,
    Chase,
    Search
}

public class EnemyAI : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform player;
    public Animator animator;

    [Header("Зрение")]
    public float viewDistance = 12f;
    public float viewAngle = 70f;
    public float hearDistance = 4f;
    public LayerMask obstacleMask;

    [Header("Движение")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float turnSpeed = 5f;
    public float stopDistance = 2f;

    [Header("Патруль")]
    public Transform[] patrolPoints;

    private EnemyState state = EnemyState.Patrol;
    private int patrolIndex = 0;
    private Vector3 lastKnownPosition;
    private float stateTimer = 0f;
    private Vector3 currentDir;

    private PlayerController playerController;

    public EnemyState CurrentState => state;

    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();
        currentDir = transform.forward;
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (obstacleMask == 0)
            obstacleMask = LayerMask.GetMask("Default");
        if (player != null)
            playerController = player.GetComponent<PlayerController>();
    }

    void Update()
    {
        if (player == null) return;

        bool canSee = CanSeePlayer(out Vector3 seenPos);
        if (canSee)
        {
            lastKnownPosition = seenPos;
            state = EnemyState.Chase;
        }
        else if (CanHearPlayer())
        {
            HearNoise(player.position);
        }

        switch (state)
        {
            case EnemyState.Patrol:
                Patrol();
                break;

            case EnemyState.Suspicious:
                stateTimer -= Time.deltaTime;
                if (MoveTo(lastKnownPosition, patrolSpeed, 1f) || stateTimer <= 0f)
                {
                    state = EnemyState.Search;
                    stateTimer = 4f;
                }
                break;

            case EnemyState.Chase:
                if (!canSee)
                {
                    state = EnemyState.Search;
                    stateTimer = 5f;
                }
                MoveTo(lastKnownPosition, chaseSpeed, stopDistance);
                break;

            case EnemyState.Search:
                MoveTo(lastKnownPosition, patrolSpeed, 1f);
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f) state = EnemyState.Patrol;
                break;
        }

        if (animator != null)
        {
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            animator.SetBool("IsFront", Vector3.Dot(toPlayer, currentDir) > 0f);
        }
    }

    void LateUpdate()
    {
        Camera camera = Camera.main;
        if (animator != null && camera != null)
            animator.transform.rotation = camera.transform.rotation;
    }

    public void HearNoise(Vector3 noisePosition)
    {
        if (!isActiveAndEnabled || state == EnemyState.Chase) return;

        state = EnemyState.Suspicious;
        lastKnownPosition = noisePosition;
        stateTimer = 3f;
    }

    bool CanSeePlayer(out Vector3 seenPos)
    {
        seenPos = Vector3.zero;

        Vector3 eyePos = transform.position + Vector3.up * 1.5f;
        Vector3 playerPos = player.position + Vector3.up * 1.5f;
        Vector3 toPlayer = playerPos - eyePos;

        float dist = toPlayer.magnitude;
        if (dist > viewDistance) return false;

        float angle = Vector3.Angle(currentDir, toPlayer.normalized);
        if (angle > viewAngle) return false;

        if (Physics.Raycast(eyePos, toPlayer.normalized, out RaycastHit hit, dist, obstacleMask))
        {
            if (hit.transform != player) return false;
        }

        seenPos = player.position;
        return true;
    }

    bool CanHearPlayer()
    {
        return playerController != null && playerController.IsRunning
            && Vector3.Distance(transform.position, player.position) < hearDistance * 1.8f;
    }

    void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Transform target = patrolPoints[patrolIndex];
        if (target == null || MoveTo(target.position, patrolSpeed, 1.5f))
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
        }

    }

    bool MoveTo(Vector3 target, float speed, float arrivalDistance)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        float distance = dir.magnitude;
        if (distance <= arrivalDistance) return true;

        Vector3 desired = dir.normalized;

        if (Physics.SphereCast(transform.position + Vector3.up * 1f, 0.5f, desired,
                               out RaycastHit hit, 2f, obstacleMask))
        {
            Vector3 left = Quaternion.Euler(0, -45, 0) * desired;
            Vector3 right = Quaternion.Euler(0, 45, 0) * desired;

            bool leftBlocked = Physics.SphereCast(transform.position + Vector3.up * 1f, 0.5f, left, out _, 2f, obstacleMask);
            bool rightBlocked = Physics.SphereCast(transform.position + Vector3.up * 1f, 0.5f, right, out _, 2f, obstacleMask);

            if (!leftBlocked) desired = left;
            else if (!rightBlocked) desired = right;
            else return false;
        }

        currentDir = Vector3.Slerp(currentDir, desired, turnSpeed * Time.deltaTime);
        transform.position += currentDir.normalized * Mathf.Min(speed * Time.deltaTime, distance);

        return false;
    }
}
