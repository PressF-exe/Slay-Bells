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

    private bool hasNoiseTarget = false;
    private Vector3 noiseTarget;

    public EnemyState CurrentState => state;

    void Start()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }
        if (obstacleMask == 0)
            obstacleMask = LayerMask.GetMask("Default");
    }

    void Update()
    {
        if (player == null) return;

        bool canSee = CanSeePlayer(out Vector3 seenPos);

        switch (state)
        {
            case EnemyState.Patrol:
                if (canSee)
                {
                    lastKnownPosition = seenPos;
                    state = EnemyState.Chase;
                }
                else if (hasNoiseTarget)
                {
                    // Сначала идём на шум предмета
                    lastKnownPosition = noiseTarget;
                    hasNoiseTarget = false;
                    state = EnemyState.Suspicious;
                    stateTimer = 3f;
                }
                else
                {
                    Patrol();
                }
                break;

            case EnemyState.Suspicious:
                MoveTo(lastKnownPosition, patrolSpeed);
                stateTimer -= Time.deltaTime;
                if (canSee)
                {
                    state = EnemyState.Chase;
                }
                else if (stateTimer <= 0f || Vector3.Distance(transform.position, lastKnownPosition) < 1.5f)
                {
                    state = EnemyState.Search;
                    stateTimer = 4f;
                }
                break;

            case EnemyState.Chase:
                if (canSee) lastKnownPosition = seenPos;
                else
                {
                    state = EnemyState.Search;
                    stateTimer = 5f;
                }
                MoveTo(lastKnownPosition, chaseSpeed);
                break;

            case EnemyState.Search:
                MoveTo(lastKnownPosition, patrolSpeed);
                stateTimer -= Time.deltaTime;
                if (canSee) state = EnemyState.Chase;
                else if (stateTimer <= 0f) state = EnemyState.Patrol;
                break;
        }

        if (animator != null)
        {
            Vector3 fromPlayer = transform.position - player.position;
            fromPlayer.y = 0f;

            Vector3 moveDir = currentDir.sqrMagnitude > 0.01f ? currentDir : transform.forward;
            moveDir.y = 0f;

            float dot = Vector3.Dot(fromPlayer.normalized, moveDir.normalized);
            bool showFront = dot < 0f;
            animator.SetBool("IsFront", showFront);
        }
    }

    public void HearNoise(Vector3 noisePosition)
    {
        if (state == EnemyState.Chase) return;

        hasNoiseTarget = true;
        noiseTarget = noisePosition;

        if (state == EnemyState.Patrol)
        {
            state = EnemyState.Suspicious;
            lastKnownPosition = noisePosition;
            stateTimer = 3f;
        }
        else if (state == EnemyState.Search)
        {
            state = EnemyState.Suspicious;
            lastKnownPosition = noisePosition;
            stateTimer = 3f;
        }
    }

    bool CanSeePlayer(out Vector3 seenPos)
    {
        seenPos = Vector3.zero;

        Vector3 eyePos = transform.position + Vector3.up * 1.5f;
        Vector3 playerPos = player.position + Vector3.up * 1.5f;
        Vector3 toPlayer = playerPos - eyePos;

        float dist = toPlayer.magnitude;
        if (dist > viewDistance) return false;

        Vector3 forward = currentDir.sqrMagnitude > 0.01f ? currentDir : transform.forward;
        float angle = Vector3.Angle(forward, toPlayer.normalized);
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
        bool running = Input.GetKey(KeyCode.LeftShift);
        if (!running) return false;

        float dist = Vector3.Distance(transform.position, player.position);
        return dist < hearDistance * 1.8f;
    }

    void Patrol()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Vector3 target = patrolPoints[patrolIndex].position;
        if (Vector3.Distance(
            new Vector3(transform.position.x, 0, transform.position.z),
            new Vector3(target.x, 0, target.z)) < 1.5f)
        {
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
        }

        MoveTo(target, patrolSpeed);
    }

    void MoveTo(Vector3 target, float speed)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.magnitude < stopDistance) return;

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
        }

        currentDir = Vector3.Slerp(currentDir, desired, turnSpeed * Time.deltaTime);
        transform.position += currentDir * speed * Time.deltaTime;

        if (Camera.main != null)
        {
            transform.LookAt(transform.position + Camera.main.transform.rotation * Vector3.forward,
                             Camera.main.transform.rotation * Vector3.up);
            transform.Rotate(0, 180, 0, Space.Self);
        }
    }
}