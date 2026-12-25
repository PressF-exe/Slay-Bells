using UnityEngine;

public class NotePickup : MonoBehaviour
{
    [Header("Ссылки")]
    public Transform player;
    public NoteUI noteUI;

    [Header("Настройки")]
    public float pickupDistance = 2.5f;
    public KeyCode pickupKey = KeyCode.E;

    [Header("Текст этой бумажки")]
    [TextArea(3, 12)]
    public string poem = "Здесь лежит стишок...";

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
            if (noteUI != null)
                noteUI.Open(poem);

            gameObject.SetActive(false);
        }
    }
}