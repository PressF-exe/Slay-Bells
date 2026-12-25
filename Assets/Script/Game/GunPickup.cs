using UnityEngine;

public class GunPickup : MonoBehaviour
{
    [Header("Подбор")]
    public float pickupDistance = 2.5f;
    public KeyCode pickupKey = KeyCode.E;
    public Transform player;

    private void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
    }

    private void Update()
    {
        if (player == null) return;
        if (Vector3.Distance(transform.position, player.position) > pickupDistance) return;

        if (Input.GetKeyDown(pickupKey))
        {
            Debug.Log("[GunPickup] E pressed, Instance=" + (GunController.Instance != null));
            if (GunController.Instance != null)
            {
                GunController.Instance.PickUpGun();
                gameObject.SetActive(false);
            }
        }
    }
}