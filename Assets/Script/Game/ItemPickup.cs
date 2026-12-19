using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    public string itemName = "Item";
    public Sprite itemSprite;
    public float pickupRange = 2f;

    private Transform player;

    private void Start()
    {
        GameObject p = GameObject.FindGameObjectWithTag("Player");
        if (p != null)
            player = p.transform;
    }

    private void Update()
    {
        if (player == null)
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