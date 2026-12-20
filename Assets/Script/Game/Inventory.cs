using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class Inventory : MonoBehaviour
{
    public static Inventory Instance;

    [Header("UI")]
    public Image iconLeft;
    public Image iconRight;
    public RectTransform selector;
    public Canvas inventoryCanvas;

    [Header("Animators")]
    public Animator leftHandAnimator;
    public Animator rightHandAnimator;

    [Header("Настройки")]
    public float takeAnimDuration = 0.85f;
    public Transform player;
    public float dropDistance = 1.5f;
    public float dropForce = 2f;

    private string[] items = new string[2];
    private Sprite[] itemSprites = new Sprite[2];
    private GameObject[] itemPrefabs = new GameObject[2];
    private int selectedSlot = 1;
    private bool isBusy = false;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        if (iconLeft != null)
        {
            iconLeft.sprite = null;
            iconLeft.color = new Color(1, 1, 1, 0);
            iconLeft.enabled = true;
        }

        if (iconRight != null)
        {
            iconRight.sprite = null;
            iconRight.color = new Color(1, 1, 1, 0);
            iconRight.enabled = true;
        }

        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        UpdateSelector();
    }

    void Update()
    {
        if (isBusy) return;

        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            selectedSlot = 0;
            UpdateSelector();
        }

        if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            selectedSlot = 1;
            UpdateSelector();
        }

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll > 0.01f)
        {
            selectedSlot = 1;
            UpdateSelector();
        }
        if (scroll < -0.01f)
        {
            selectedSlot = 0;
            UpdateSelector();
        }

        if (Input.GetKeyDown(KeyCode.G))
            DropSelected();
    }

    public bool TryAddItem(string itemName, Sprite sprite, GameObject itemObject)
    {
        if (isBusy) return false;

        if (string.IsNullOrEmpty(items[1]))
        {
            StartCoroutine(TakeItemCoroutine(1, itemName, sprite, itemObject));
            return true;
        }

        if (string.IsNullOrEmpty(items[0]))
        {
            StartCoroutine(TakeItemCoroutine(0, itemName, sprite, itemObject));
            return true;
        }

        Debug.Log("Обе руки заняты! Нажми G, чтобы выбросить предмет.");
        return false;
    }

    IEnumerator TakeItemCoroutine(int slot, string itemName, Sprite sprite, GameObject itemObject)
    {
        isBusy = true;

        if (slot == 1 && rightHandAnimator != null)
        {
            rightHandAnimator.ResetTrigger("Take");
            rightHandAnimator.SetTrigger("Take");
            selectedSlot = 1;
        }
        else if (slot == 0 && leftHandAnimator != null)
        {
            leftHandAnimator.ResetTrigger("Take");
            leftHandAnimator.SetTrigger("Take");
            selectedSlot = 0;
        }

        UpdateSelector();

        yield return new WaitForSeconds(takeAnimDuration);

        items[slot] = itemName;
        itemSprites[slot] = sprite;
        itemPrefabs[slot] = itemObject;

        if (slot == 1)
        {
            iconRight.sprite = sprite;
            iconRight.color = Color.white;
            iconRight.enabled = true;
        }
        else
        {
            iconLeft.sprite = sprite;
            iconLeft.color = Color.white;
            iconLeft.enabled = true;
        }

        if (itemObject != null)
        {
            NoiseSource noise = itemObject.GetComponent<NoiseSource>();
            if (noise != null) noise.enabled = false;

            itemObject.SetActive(false);
        }

        if (slot == 1 && rightHandAnimator != null)
            rightHandAnimator.ResetTrigger("Take");
        else if (slot == 0 && leftHandAnimator != null)
            leftHandAnimator.ResetTrigger("Take");

        isBusy = false;
        UpdateSelector();
    }

    void DropSelected()
    {
        if (isBusy) return;

        int slot = selectedSlot;

        if (string.IsNullOrEmpty(items[slot]))
            return;

        if (itemPrefabs[slot] != null)
        {
            GameObject dropped = itemPrefabs[slot];
            Vector3 pos = player != null
                ? player.position + player.forward * dropDistance
                : Vector3.zero;

            dropped.transform.position = pos;
            dropped.SetActive(true);

            Rigidbody rb = dropped.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;

                if (player != null)
                    rb.AddForce(player.forward * dropForce, ForceMode.Impulse);
            }

            NoiseSource noise = dropped.GetComponent<NoiseSource>();
            if (noise != null) noise.enabled = true;
        }

        items[slot] = "";
        itemSprites[slot] = null;
        itemPrefabs[slot] = null;

        if (slot == 1)
        {
            iconRight.sprite = null;
            iconRight.color = new Color(1, 1, 1, 0);
        }
        else
        {
            iconLeft.sprite = null;
            iconLeft.color = new Color(1, 1, 1, 0);
        }

        UpdateSelector();
    }

    void UpdateSelector()
    {
        if (selector != null)
        {
            selector.anchoredPosition = selectedSlot == 1
                ? new Vector2(100, 0)
                : new Vector2(0, 0);
        }
    }
}