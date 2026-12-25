using UnityEngine;

public class DoorLock : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform player;
    public GameObject lockVisual;
    public GameObject doorVisual;
    public Collider blocker;

    [Header("Настройки")]
    public float interactDistance = 2.5f;
    public KeyCode interactKey = KeyCode.E;
    public string requiredItem = "key";

    private bool opened;

    private void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (blocker == null)
            blocker = GetComponent<Collider>();
    }

    private void Update()
    {
        if (opened || player == null) return;
        if (Vector3.Distance(transform.position, player.position) > interactDistance) return;

        if (Input.GetKeyDown(interactKey))
            TryOpen();
    }

    private void TryOpen()
    {
        if (!HasRequiredItem())
        {
            Debug.Log("Нужен ключ!");
            return;
        }

        opened = true;

        if (lockVisual != null) lockVisual.SetActive(false);
        if (doorVisual != null) doorVisual.SetActive(false);
        if (blocker != null) blocker.enabled = false;

        if (Inventory.Instance != null)
            Inventory.Instance.RemoveItem(requiredItem);
    }

    private bool HasRequiredItem()
    {
        if (Inventory.Instance == null) return false;
        return Inventory.Instance.HasItem(requiredItem);
    }
}