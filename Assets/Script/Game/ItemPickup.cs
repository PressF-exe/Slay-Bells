using UnityEngine;
using UnityEngine.AI;

public class ItemPickup : MonoBehaviour
{
    public string itemName = "Item";
    public Sprite itemSprite;
    public float pickupRange = 2f;

    private Transform player;
    private Transform homeParent;
    private Quaternion homeRotation;
    private Rigidbody body;
    private NavMeshObstacle navigationObstacle;
    private bool reserved;

    public Vector3 HomePosition { get; private set; }
    public bool CanBeReturned => body != null && isActiveAndEnabled && !reserved
        && (transform.position - HomePosition).sqrMagnitude > .16f
        && body.linearVelocity.sqrMagnitude < .0625f;

    private void Awake()
    {
        homeParent = transform.parent;
        HomePosition = transform.position;
        homeRotation = transform.rotation;
        body = GetComponent<Rigidbody>();
        navigationObstacle = GetComponent<NavMeshObstacle>();
        if (navigationObstacle == null && TryGetComponent(out SphereCollider sphere))
        {
            navigationObstacle = gameObject.AddComponent<NavMeshObstacle>();
            navigationObstacle.shape = NavMeshObstacleShape.Capsule;
            navigationObstacle.center = sphere.center;
            navigationObstacle.radius = sphere.radius;
            navigationObstacle.height = sphere.radius * 2f;
            navigationObstacle.carving = true;
            navigationObstacle.carvingMoveThreshold = .05f;
        }
    }

    public bool TryReserve()
    {
        if (reserved || !isActiveAndEnabled) return false;
        reserved = true;
        return true;
    }

    public void ReleaseReservation()
    {
        reserved = false;
    }

    public bool TryCarry(Transform carrier)
    {
        if (!CanBeReturned || !TryReserve()) return false;
        SetHeld();
        transform.SetParent(carrier);
        transform.localPosition = new Vector3(0f, 1.25f, .55f);
        return true;
    }

    public void RestoreHome()
    {
        transform.SetParent(homeParent);
        transform.SetPositionAndRotation(HomePosition, homeRotation);
        body.detectCollisions = true;
        if (navigationObstacle != null)
            navigationObstacle.enabled = true;
        ReleaseReservation();
    }

    public void DropFromEnemy()
    {
        Vector3 position = transform.parent.position + Vector3.up;
        transform.SetParent(homeParent);
        transform.position = position;
        body.isKinematic = false;
        body.detectCollisions = true;
        body.useGravity = true;
        if (navigationObstacle != null)
            navigationObstacle.enabled = true;
        ReleaseReservation();
    }

    private void SetHeld()
    {
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.isKinematic = true;
        body.detectCollisions = false;
        if (navigationObstacle != null)
            navigationObstacle.enabled = false;
        if (TryGetComponent(out NoiseSource noise))
            noise.enabled = false;
    }

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
            player = p.transform;
    }

    private void Update()
    {
        if (player == null || reserved)
            return;

        float dist = Vector3.Distance(transform.position, player.position);
        if (dist <= pickupRange && Input.GetKeyDown(KeyCode.E))
        {
            if (Inventory.Instance != null)
            {
                Inventory.Instance.TryAddItem(itemName, itemSprite, gameObject);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, pickupRange);
    }
}
