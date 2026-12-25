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

    [Header("Использование")]
    public KeyCode useKey = KeyCode.E;
    public float useAnimDuration = 1.2f;
    public Animator useAnimator;
    public string useCookieTrigger = "Eat";
    public string useCocoaTrigger = "Drink";
    public string useForkTrigger = "Fork";

    [Header("Для врага (Screamer)")]
    public float cupBuffMemorySeconds = 600f;

    private string[] items = new string[2];
    private Sprite[] itemSprites = new Sprite[2];
    private GameObject[] itemPrefabs = new GameObject[2];
    private int selectedSlot = 1;
    private bool isBusy = false;

    private float lastCupUseTime = float.NegativeInfinity;
    private float lastForkUseTime = float.NegativeInfinity;

    private bool forkWindowOpen = false;
    private bool gunEquipped = false;

    public bool UsedCupRecently => Time.time - lastCupUseTime <= cupBuffMemorySeconds;
    public float TimeSinceForkUse => Time.time - lastForkUseTime;

    public bool HasFork
    {
        get
        {
            for (int i = 0; i < items.Length; i++)
            {
                if (!string.IsNullOrEmpty(items[i]) &&
                    (items[i].ToLower().Contains("fork") || items[i].ToLower().Contains("вилк")))
                    return true;
            }
            return false;
        }
    }

    public void SetForkWindow(bool open)
    {
        forkWindowOpen = open;
    }

    public bool IsGunEquipped => gunEquipped;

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

        if (Input.GetKeyDown(KeyCode.G) && !gunEquipped)
            DropSelected();

        if (Input.GetKeyDown(useKey) && !gunEquipped)
            UseSelected();
    }

    public void SetGunEquipped(Sprite gunSprite)
    {
        gunEquipped = true;

        items[0] = "";
        items[1] = "Gun";
        itemSprites[0] = null;
        itemSprites[1] = gunSprite;
        itemPrefabs[0] = null;
        itemPrefabs[1] = null;

        if (iconLeft != null)
        {
            iconLeft.sprite = null;
            iconLeft.color = new Color(1, 1, 1, 0);
        }

        if (iconRight != null)
        {
            iconRight.sprite = gunSprite;
            iconRight.color = Color.white;
            iconRight.enabled = true;
            iconRight.preserveAspect = true;
        }

        selectedSlot = 1;
        UpdateSelector();
    }

    public void ClearAll()
    {
        for (int slot = 0; slot < items.Length; slot++)
        {
            if (string.IsNullOrEmpty(items[slot])) continue;
            if (itemPrefabs[slot] != null)
            {
                GameObject dropped = itemPrefabs[slot];
                float distance = dropDistance;
                if (player != null && Physics.SphereCast(player.position, .4f, player.forward, out RaycastHit wall,
                    dropDistance, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore))
                    distance = Mathf.Max(0f, wall.distance - .05f);

                Vector3 pos = player != null ? player.position + player.forward * distance : Vector3.zero;

                dropped.transform.position = pos;
                dropped.SetActive(true);

                if (dropped.TryGetComponent(out ItemPickup pickup))
                    pickup.ReleaseReservation();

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
                if (noise != null) noise.OnThrown();
            }

            items[slot] = "";
            itemSprites[slot] = null;
            itemPrefabs[slot] = null;
        }

        if (iconLeft != null)
        {
            iconLeft.sprite = null;
            iconLeft.color = new Color(1, 1, 1, 0);
        }

        if (iconRight != null)
        {
            iconRight.sprite = null;
            iconRight.color = new Color(1, 1, 1, 0);
        }

        UpdateSelector();
    }

    void UseSelected()
    {
        if (isBusy) return;

        int slot = selectedSlot;
        if (string.IsNullOrEmpty(items[slot])) return;

        string itemName = items[slot].ToLower();
        bool isFork = itemName.Contains("fork") || itemName.Contains("вилк");

        if (isFork && !forkWindowOpen)
        {
            Debug.Log("Вилку можно использовать только во время скримера!");
            return;
        }

        if (itemName.Contains("cookie") || itemName.Contains("печень"))
        {
            if (PlayerHealth.Instance != null)
                PlayerHealth.Instance.HealPercent(0.2f);

            PlayUseAnimation(useCookieTrigger);
        }
        else if (itemName.Contains("cocoa") || itemName.Contains("какао") || itemName.Contains("cup") || itemName.Contains("чашк"))
        {
            lastCupUseTime = Time.time;

            if (PlayerHealth.Instance != null)
                PlayerHealth.Instance.ApplyPanicSlow(0.5f, 30f);

            PlayUseAnimation(useCocoaTrigger);
        }
        else if (isFork)
        {
            lastForkUseTime = Time.time;
            PlayUseAnimation(useForkTrigger);
        }
        else
        {
            return;
        }

        StartCoroutine(ConsumeItem(slot));
    }

    void PlayUseAnimation(string trigger)
    {
        Animator target = useAnimator != null ? useAnimator : (selectedSlot == 1 ? rightHandAnimator : leftHandAnimator);
        if (target != null && !string.IsNullOrEmpty(trigger))
        {
            target.ResetTrigger(trigger);
            target.SetTrigger(trigger);
        }
    }

    IEnumerator ConsumeItem(int slot)
    {
        isBusy = true;
        yield return new WaitForSeconds(useAnimDuration);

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

        isBusy = false;
        UpdateSelector();
    }

    public bool TryAddItem(string itemName, Sprite sprite, GameObject itemObject)
    {
        if (isBusy) return false;
        if (gunEquipped) return false;

        int slot = string.IsNullOrEmpty(items[1]) ? 1 : 0;
        if (!string.IsNullOrEmpty(items[slot]))
        {
            Debug.Log("Обе руки заняты! Нажми G, чтобы выбросить предмет.");
            return false;
        }

        if (itemObject != null && itemObject.TryGetComponent(out ItemPickup pickup) && !pickup.TryReserve())
            return false;

        StartCoroutine(TakeItemCoroutine(slot, itemName, sprite, itemObject));
        return true;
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
        if (gunEquipped) return;

        int slot = selectedSlot;
        if (string.IsNullOrEmpty(items[slot])) return;

        if (itemPrefabs[slot] != null)
        {
            GameObject dropped = itemPrefabs[slot];
            float distance = dropDistance;
            if (player != null && Physics.SphereCast(player.position, .4f, player.forward, out RaycastHit wall,
                dropDistance, LayerMask.GetMask("Default"), QueryTriggerInteraction.Ignore))
                distance = Mathf.Max(0f, wall.distance - .05f);

            Vector3 pos = player != null ? player.position + player.forward * distance : Vector3.zero;

            dropped.transform.position = pos;
            dropped.SetActive(true);

            if (dropped.TryGetComponent(out ItemPickup pickup))
                pickup.ReleaseReservation();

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
            if (noise != null) noise.OnThrown();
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

    public bool HasItem(string itemName)
    {
        string lower = itemName.ToLower();
        for (int i = 0; i < items.Length; i++)
        {
            if (!string.IsNullOrEmpty(items[i]) && items[i].ToLower().Contains(lower))
                return true;
        }
        return false;
    }

    public void RemoveItem(string itemName)
    {
        string lower = itemName.ToLower();
        for (int i = 0; i < items.Length; i++)
        {
            if (!string.IsNullOrEmpty(items[i]) && items[i].ToLower().Contains(lower))
            {
                items[i] = "";
                itemSprites[i] = null;
                itemPrefabs[i] = null;

                if (i == 1 && iconRight != null)
                {
                    iconRight.sprite = null;
                    iconRight.color = new Color(1, 1, 1, 0);
                }
                else if (i == 0 && iconLeft != null)
                {
                    iconLeft.sprite = null;
                    iconLeft.color = new Color(1, 1, 1, 0);
                }

                UpdateSelector();
                return;
            }
        }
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