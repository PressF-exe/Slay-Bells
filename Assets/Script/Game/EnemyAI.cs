using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public enum EnemyState
{
    Patrol,
    Suspicious,
    Chase,
    Search,
    ReturnItem
}

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    private static readonly float[] SearchAngles = { 0f, 60f, -60f, 120f, -120f };
    private static readonly float[] PatrolAngles = { 0f, 15f, -15f, 35f, -35f, 60f, -60f, 90f, -90f, 135f, -135f, 180f };

    public Transform player;
    public Animator animator;

    [Header("Зрение и слух")]
    public float viewDistance = 12f;
    public float viewAngle = 70f;
    public float hearDistance = 4f;
    public LayerMask obstacleMask = 1;

    [Header("Движение")]
    public float patrolSpeed = 2f;
    public float chaseSpeed = 4f;
    public float turnSpeed = 5f;
    public float stopDistance = 2f;
    public float wanderRadius = 6f;

    [Header("Ползание (Crawl)")]
    public float crawlHeight = 0.8f;
    public LayerMask gapMask = 1;
    public float crawlSpeed = 1.5f;
    public string crawlBoolParam = "IsCrawling";
    public float crawlMemoryDuration = 15f;

    private EnemyState state;
    private NavMeshAgent agent;
    private NavMeshPath path;
    private PlayerController playerController;
    private ItemPickup[] roomItems;
    private ItemPickup returnItem;
    private bool carryingItem;
    private Vector3 lastKnownPosition;
    private Vector3 observedDirection;
    private float lastSightTime = float.NegativeInfinity;
    private float playerTrailUntil;
    private float nextFootstep;
    private float listenUntil;
    private Vector3 searchDestination;
    private Vector3 searchDirection;
    private readonly List<Vector3> checkedSearchPoints = new List<Vector3>();
    private float lookUntil;
    private bool searchHurry;
    private bool walkingPatrol;
    private Vector3 patrolDestination;
    private Vector3 previousPatrolStart;
    private Vector3 progressPosition;
    private float lastPatrolProgress;
    private float chaseBurstUntil;
    private float stateUntil;
    private float nextDecision;
    private float nextItemScan;

    private bool isCrawling;
    private CapsuleCollider body;
    private float standingBodyHeight;
    private Vector3 standingBodyCenter;
    private VentPassage[] vents;
    private Vector3 ventEntrance;
    private Vector3 ventExit;
    private float ventUntil;
    private Vector3 crawlStart;
    private Vector3 crawlDestination;
    private SpriteRenderer spriteRenderer;
    private Vector3 standingSpriteScale;
    private Vector3 standingSpritePosition;

    public EnemyState CurrentState => state;
    public bool IsCrawling => isCrawling;

    private void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (player != null)
            playerController = player.GetComponent<PlayerController>();
        roomItems = FindObjectsByType<ItemPickup>();
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        body = GetComponent<CapsuleCollider>();
        if (body != null)
        {
            agent.radius = body.radius;
            standingBodyHeight = body.height;
            standingBodyCenter = body.center;
        }
        vents = FindObjectsByType<VentPassage>();
        if (animator != null)
        {
            spriteRenderer = animator.GetComponent<SpriteRenderer>();
            standingSpriteScale = animator.transform.localScale;
            standingSpritePosition = animator.transform.localPosition;
        }
        path = new NavMeshPath();

        Vector3 spawn = transform.position;
        if (Physics.Raycast(spawn + Vector3.up * .5f, Vector3.down, out RaycastHit floor, 3f,
            obstacleMask, QueryTriggerInteraction.Ignore))
            spawn = floor.point;

        if (NavMesh.SamplePosition(spawn, out NavMeshHit start, 1.5f, agent.areaMask)
            && !Physics.Linecast(spawn + Vector3.up * .4f, start.position + Vector3.up * .4f,
                obstacleMask, QueryTriggerInteraction.Ignore))
        {
            transform.position = start.position;
            agent.enabled = true;
        }
        else
        {
            Debug.LogWarning("Враг не может начать движение: рядом с точкой появления нет доступного пола на NavMesh.", this);
        }

        if (animator != null && !string.IsNullOrEmpty(crawlBoolParam))
            animator.SetBool(crawlBoolParam, false);
    }

    private void Update()
    {
        if (isCrawling)
        {
            UpdateManualCrawl();
            UpdateAnimator();
            return;
        }

        if (!agent.isOnNavMesh) return;

        if (CanSeePlayer())
        {
            Vector3 movement = player.position - lastKnownPosition;
            movement.y = 0f;
            if (Time.time - lastSightTime <= .6f && movement.sqrMagnitude > .0001f)
                observedDirection = movement.normalized;
            else if (Time.time - lastSightTime > .6f)
                observedDirection = Vector3.zero;

            ObserveVent(movement);
            lastKnownPosition = player.position;
            lastSightTime = Time.time;
            playerTrailUntil = Time.time + 6f;

            EnterState(EnemyState.Chase);
        }
        else if (state == EnemyState.Chase)
        {
            if (Time.time - lastSightTime > .45f)
                EnterState(EnemyState.Search, 15f);
        }
        else if (Time.time >= nextFootstep && CanHearFootsteps())
        {
            nextFootstep = Time.time + .3f;
            ReactToNoise(player.position, true);
        }

        if (ApproachVent())
        {
            if (!isCrawling) Face(agent.desiredVelocity);
            UpdateAnimator();
            return;
        }

        switch (state)
        {
            case EnemyState.Patrol:
                Wander();
                break;
            case EnemyState.Chase:
                float speed = Time.time < chaseBurstUntil ? chaseSpeed * 1.15f : chaseSpeed;
                Pursue(lastKnownPosition, speed, stopDistance);
                break;
            case EnemyState.Suspicious:
                if (Time.time < listenUntil)
                    Face(lastKnownPosition - transform.position);
                else
                    Pursue(lastKnownPosition, patrolSpeed, 1f);
                if (Time.time >= stateUntil || Reached(lastKnownPosition, 1f))
                    EnterState(EnemyState.Search, 15f);
                break;
            case EnemyState.Search:
                SearchArea();
                break;
            case EnemyState.ReturnItem:
                ReturnMisplacedItem();
                break;
        }

        Vector3 heading = agent.velocity;
        if (heading.sqrMagnitude < .04f)
            heading = agent.desiredVelocity;
        heading.y = 0f;
        if (heading.sqrMagnitude > .01f)
            Face(heading);
        else if (state == EnemyState.Chase)
            Face(lastKnownPosition - transform.position);

        UpdateAnimator();
    }

    private void UpdateAnimator()
    {
        if (animator == null || player == null) return;

        Vector3 toPlayer = player.position - transform.position;
        toPlayer.y = 0f;
        animator.SetBool("IsFront", Vector3.Dot(toPlayer, transform.forward) > 0f);
        float speed = agent.enabled && agent.isOnNavMesh ? agent.velocity.magnitude / Mathf.Max(.1f, patrolSpeed) : 0f;
        bool leavingCrawl = animator.GetCurrentAnimatorStateInfo(0).IsName("FatherClimb");
        animator.speed = isCrawling || leavingCrawl || animator.IsInTransition(0)
            ? 1f : Mathf.Clamp(speed, 0f, 1.8f);
    }

    private void ObserveVent(Vector3 movement)
    {
        if (playerController == null || !playerController.IsCrouching) return;

        foreach (VentPassage vent in vents)
        {
            if (!vent.isActiveAndEnabled || !vent.TryObserveEntry(transform.position,
                playerController.FeetPosition, movement, out Vector3 entrance, out Vector3 exit))
                continue;

            ventEntrance = entrance;
            ventExit = exit;
            ventUntil = Time.time + crawlMemoryDuration;
            return;
        }
    }

    private bool ApproachVent()
    {
        if (Time.time >= ventUntil) return false;

        if (!Reached(ventEntrance, .2f))
        {
            if (Time.time < nextDecision) return true;
            nextDecision = Time.time + .2f;
            if (TryGoTo(ventEntrance, chaseSpeed, .04f)) return true;
            ventUntil = 0f;
            return false;
        }

        ventUntil = 0f;
        Vector3 direction = (ventExit - ventEntrance).normalized;
        if (!NavMesh.SamplePosition(ventExit, out NavMeshHit exit, .35f, agent.areaMask)
            || Vector3.Dot(exit.position - ventExit, direction) < -.15f
            || CrawlBlocked(transform.position, exit.position))
            return false;

        crawlStart = transform.position;
        crawlDestination = exit.position;
        isCrawling = true;
        if (body != null)
        {
            body.height = crawlHeight;
            body.center = new Vector3(standingBodyCenter.x, crawlHeight * .5f, standingBodyCenter.z);
        }
        agent.ResetPath();
        agent.enabled = false;
        animator?.SetBool(crawlBoolParam, true);
        return true;
    }

    private bool CrawlBlocked(Vector3 from, Vector3 to)
    {
        Vector3 travel = to - from;
        float radius = body != null ? Mathf.Min(body.radius, crawlHeight * .5f) : .3f;
        Vector3 bottom = from + Vector3.up * (radius + .02f);
        Vector3 top = from + Vector3.up * (crawlHeight - radius + .02f);
        return travel.sqrMagnitude > .000001f && Physics.CapsuleCast(bottom, top, radius, travel.normalized,
            travel.magnitude, gapMask, QueryTriggerInteraction.Ignore);
    }

    private void UpdateManualCrawl()
    {
        Face(crawlDestination - transform.position);
        Vector3 next = Vector3.MoveTowards(transform.position, crawlDestination, crawlSpeed * Time.deltaTime);
        if (CrawlBlocked(transform.position, next))
        {
            crawlDestination = crawlStart;
            return;
        }

        transform.position = next;
        if ((next - crawlDestination).sqrMagnitude > .000001f) return;

        isCrawling = false;
        if (body != null)
        {
            body.height = standingBodyHeight;
            body.center = standingBodyCenter;
        }
        animator?.SetBool(crawlBoolParam, false);
        agent.enabled = true;
        if (!agent.isOnNavMesh) return;

        lastKnownPosition = transform.position;
        observedDirection = (crawlDestination - crawlStart).normalized;
        bool alreadySearching = state == EnemyState.Search;
        EnterState(EnemyState.Search, 15f);
        if (alreadySearching)
            ResetSearch();
        nextDecision = 0f;
    }

    private void LateUpdate()
    {
        Camera camera = Camera.main;
        if (animator == null || camera == null) return;

        Vector3 forward = camera.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude > .01f)
            animator.transform.rotation = Quaternion.LookRotation(forward);

        if (spriteRenderer == null || spriteRenderer.sprite == null) return;

        animator.transform.localScale = standingSpriteScale;
        animator.transform.localPosition = standingSpritePosition;
        if (!animator.GetCurrentAnimatorStateInfo(0).IsName("FatherClimb")) return;

        Bounds bounds = spriteRenderer.sprite.bounds;
        Vector3 scale = standingSpriteScale;
        scale.y = Mathf.Min(scale.y, crawlHeight / bounds.size.y);
        animator.transform.localScale = scale;
        Vector3 position = standingSpritePosition;
        position.y = -bounds.min.y * scale.y;
        animator.transform.localPosition = position;
    }

    private void OnDisable()
    {
        ReleaseItem();
    }

    public void HearNoise(Vector3 noisePosition)
    {
        ReactToNoise(noisePosition, false);
    }

    private void ReactToNoise(Vector3 noisePosition, bool footsteps)
    {
        if (!isActiveAndEnabled || agent == null || !agent.enabled || !agent.isOnNavMesh || state == EnemyState.Chase)
            return;

        bool followingPlayer = Time.time < playerTrailUntil;
        if (!footsteps && followingPlayer) return;

        if (footsteps)
            playerTrailUntil = Time.time + 5f;

        Vector3 movement = noisePosition - lastKnownPosition;
        if ((state == EnemyState.Suspicious || state == EnemyState.Search)
            && movement.sqrMagnitude < 1f && (!footsteps || followingPlayer))
            return;

        movement.y = 0f;
        observedDirection = footsteps && followingPlayer ? movement.normalized : Vector3.zero;
        lastKnownPosition = noisePosition;
        if (state != EnemyState.Suspicious)
            listenUntil = Time.time + (footsteps ? .12f : .45f);
        EnterState(EnemyState.Suspicious, 3f);
    }

    private bool CanHearFootsteps()
    {
        if (playerController == null || !playerController.gameObject.activeInHierarchy || !playerController.IsRunning)
            return false;

        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > hearDistance * 1.8f) return false;

        return distance < hearDistance || !Physics.Linecast(transform.position + Vector3.up,
            player.position, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private bool CanSeePlayer()
    {
        if (player == null || !player.gameObject.activeInHierarchy) return false;

        float angle = Time.time - lastSightTime <= .6f ? viewAngle + 30f : viewAngle;
        if (playerController != null && playerController.IsCrouching
            && CanSee(playerController.FeetPosition + Vector3.up * .9f, angle))
            return true;
        return CanSee(player.position + Vector3.up * .5f, angle) || CanSee(player.position, angle);
    }

    private bool CanSee(Vector3 target, float angle)
    {
        Vector3 eye = transform.position + Vector3.up * 1.9f;
        Vector3 direction = target - eye;
        Vector3 horizontal = new Vector3(direction.x, 0f, direction.z);
        return direction.sqrMagnitude <= viewDistance * viewDistance
            && Vector3.Angle(transform.forward, horizontal) <= angle
            && !Physics.Linecast(eye, target, obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private void EnterState(EnemyState next, float duration = 0f)
    {
        stateUntil = Time.time + duration;
        if (state == next) return;

        if (state == EnemyState.ReturnItem)
            ReleaseItem();
        searchHurry = state == EnemyState.Chase;
        state = next;
        walkingPatrol = false;
        nextDecision = 0f;
        if (agent.enabled)
            agent.ResetPath();
        if (next == EnemyState.Chase)
            chaseBurstUntil = Time.time + .8f;
        if (next == EnemyState.Search)
            ResetSearch();
    }

    private void ResetSearch()
    {
        searchDestination = lastKnownPosition;
        searchDirection = observedDirection.sqrMagnitude > .01f ? observedDirection : transform.forward;
        checkedSearchPoints.Clear();
        checkedSearchPoints.Add(lastKnownPosition);
        lookUntil = 0f;
    }

    private bool Arrived => agent.enabled && agent.hasPath && !agent.pathPending
        && agent.remainingDistance <= agent.stoppingDistance + .15f;

    private bool TryGoTo(Vector3 target, float speed, float stoppingDistance)
    {
        if (!agent.enabled || !agent.isOnNavMesh) return false;
        if (!NavMesh.SamplePosition(target, out NavMeshHit hit, 1.5f, agent.areaMask))
            return false;

        agent.speed = speed;
        agent.stoppingDistance = stoppingDistance;
        if (agent.hasPath && !agent.isPathStale && agent.pathStatus == NavMeshPathStatus.PathComplete
            && (agent.destination - hit.position).sqrMagnitude < .04f)
            return true;

        if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
            return false;

        return agent.SetPath(path);
    }

    private void Pursue(Vector3 target, float speed, float stoppingDistance)
    {
        if (Time.time < nextDecision) return;
        nextDecision = Time.time + .25f;

        if (Reached(target, stoppingDistance))
            agent.ResetPath();
        else if (!TryGoTo(target, speed, .05f))
            agent.ResetPath();
    }

    private void SearchArea()
    {
        if (Time.time >= stateUntil)
        {
            EnterState(EnemyState.Patrol);
            return;
        }

        if (Reached(searchDestination, .85f) || Arrived)
        {
            if (lookUntil == 0f)
            {
                agent.ResetPath();
                lookUntil = Time.time + .85f;
            }

            if (Time.time < lookUntil)
            {
                float angle = lookUntil - Time.time > .45f ? 55f : -40f;
                Face(Quaternion.Euler(0f, angle, 0f) * searchDirection);
                return;
            }
        }
        else
        {
            if (Time.time < nextDecision) return;
            nextDecision = Time.time + .25f;
            float speed = searchHurry && checkedSearchPoints.Count == 1
                ? (chaseSpeed + patrolSpeed) * .5f : patrolSpeed;
            if (TryGoTo(searchDestination, speed, .25f)) return;
        }

        if (PickSearchDestination())
        {
            lookUntil = 0f;
            return;
        }
        EnterState(EnemyState.Patrol);
    }

    private bool PickSearchDestination()
    {
        if (checkedSearchPoints.Count >= 5) return false;

        Vector3 destination = default;
        float bestScore = float.NegativeInfinity;
        foreach (float angle in SearchAngles)
        {
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * searchDirection;
            float radius = searchHurry ? 3.5f : 2.5f;
            Vector3 candidate = lastKnownPosition + direction * radius;
            if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 1.3f, agent.areaMask)
                || Mathf.Abs(hit.position.y - lastKnownPosition.y) > 1.75f
                || Reached(hit.position, 1.25f)
                || checkedSearchPoints.Exists(point => (point - hit.position).sqrMagnitude < 2.25f)
                || !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
                continue;

            float length = 0f;
            Vector3 previous = transform.position;
            foreach (Vector3 corner in path.corners)
            {
                length += Vector3.Distance(previous, corner);
                previous = corner;
            }

            float lead = Vector3.Dot(direction, searchDirection) * (searchHurry ? 4f : 1f);
            float score = lead - length * .35f;
            if (score <= bestScore) continue;

            bestScore = score;
            destination = hit.position;
        }

        if (float.IsNegativeInfinity(bestScore) || !TryGoTo(destination, patrolSpeed, .25f))
            return false;

        checkedSearchPoints.Add(destination);
        searchDestination = destination;
        return true;
    }

    private void Face(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > .01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction),
                turnSpeed * Time.deltaTime);
    }

    private void Wander()
    {
        if (Time.time >= nextItemScan)
        {
            nextItemScan = Time.time + .4f;
            foreach (ItemPickup item in roomItems)
            {
                if (item == null || !item.CanBeReturned || !CanSee(item.transform.position, viewAngle))
                    continue;

                EnterState(EnemyState.ReturnItem, 12f);
                if (TryGoTo(item.transform.position, patrolSpeed, .05f))
                {
                    returnItem = item;
                    return;
                }
                EnterState(EnemyState.Patrol);
            }
        }

        if (walkingPatrol)
        {
            if ((transform.position - progressPosition).sqrMagnitude >= .04f)
            {
                progressPosition = transform.position;
                lastPatrolProgress = Time.time;
            }

            bool arrived = Reached(patrolDestination, .3f) || Arrived;
            if (!arrived && agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete
                && Time.time - lastPatrolProgress < 1.25f)
            {
                agent.speed = patrolSpeed * Mathf.Lerp(.88f, 1.08f, .5f + .5f * Mathf.Sin(Time.time * 2.4f));
                return;
            }

            walkingPatrol = false;
            agent.ResetPath();
            nextDecision = arrived ? Time.time + Random.Range(.2f, .55f) : Time.time;
        }

        if (Time.time < nextDecision) return;

        nextDecision = Time.time + .35f;
        Vector3 position = transform.position;
        float bestScore = float.NegativeInfinity;
        Vector3 destination = position;
        foreach (float angle in PatrolAngles)
        {
            Vector3 direction = Quaternion.Euler(0f, angle, 0f) * transform.forward;
            Vector3 far = position + direction * wanderRadius;
            ConsiderPatrolPoint(far, position, ref destination, ref bestScore);
            ConsiderPatrolPoint(position + direction * (wanderRadius * .5f), position, ref destination, ref bestScore);
            if (agent.Raycast(far, out NavMeshHit edge))
                ConsiderPatrolPoint(edge.position - direction * .15f, position, ref destination, ref bestScore);
        }

        if (float.IsNegativeInfinity(bestScore) || !TryGoTo(destination, patrolSpeed, .15f))
            return;

        walkingPatrol = true;
        patrolDestination = agent.destination;
        previousPatrolStart = progressPosition = position;
        lastPatrolProgress = Time.time;
    }

    private void ConsiderPatrolPoint(Vector3 candidate, Vector3 origin, ref Vector3 destination, ref float bestScore)
    {
        if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, .7f, agent.areaMask))
            return;

        Vector3 offset = hit.position - origin;
        if (offset.sqrMagnitude < .64f) return;

        float forwardBias = Vector3.Dot(offset.normalized, transform.forward) * .8f;
        float backtrackPenalty = (hit.position - previousPatrolStart).sqrMagnitude < 2.25f ? 2f : 0f;
        float score = offset.magnitude + forwardBias - backtrackPenalty + Random.Range(0f, .4f);
        if (score <= bestScore || !agent.CalculatePath(hit.position, path)
            || path.status != NavMeshPathStatus.PathComplete)
            return;

        bestScore = score;
        destination = hit.position;
    }

    private void ReturnMisplacedItem()
    {
        if (returnItem == null || Time.time >= stateUntil || (!carryingItem && !returnItem.CanBeReturned))
        {
            EnterState(EnemyState.Patrol);
            return;
        }

        Vector3 target = carryingItem ? returnItem.HomePosition : returnItem.transform.position;
        if (Reached(target, 1.1f))
        {
            if (carryingItem)
            {
                returnItem.RestoreHome();
                returnItem = null;
                EnterState(EnemyState.Patrol);
            }
            else if (returnItem.TryCarry(transform))
            {
                carryingItem = true;
                nextDecision = 0f;
            }
            return;
        }

        if (Time.time < nextDecision) return;
        nextDecision = Time.time + .35f;
        if (!TryGoTo(target, patrolSpeed, .05f))
            EnterState(EnemyState.Patrol);
    }

    private bool Reached(Vector3 target, float distance)
    {
        Vector3 offset = target - transform.position;
        var targetAtBodyHeight = new Vector3(target.x, transform.position.y + .5f, target.z);
        return Mathf.Abs(offset.y) <= 1.5f && offset.x * offset.x + offset.z * offset.z <= distance * distance
            && !Physics.Linecast(transform.position + Vector3.up * .5f, targetAtBodyHeight,
                obstacleMask, QueryTriggerInteraction.Ignore);
    }

    private void ReleaseItem()
    {
        if (carryingItem && returnItem != null)
            returnItem.DropFromEnemy();
        carryingItem = false;
        returnItem = null;
    }
}
