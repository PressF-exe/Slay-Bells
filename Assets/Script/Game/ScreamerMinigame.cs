using UnityEngine;
using UnityEngine.UI;

public class ScreamerMinigame : MonoBehaviour
{
    public static ScreamerMinigame Instance;

    [Header("UI")]
    public GameObject root;
    public Image fillBar;
    public Image frameImage;
    public Image spacePrompt;
    [Header("Настройки")]
    public float pressBoost = 0.08f;
     public float decay = 0.25f;

    [Header("Пульс SPACE")]
    public float minPulseSpeed = 2f;
    public float maxPulseSpeed = 8f;
    public float maxPulseScale = 1.25f;

    private float value;
    private bool active;
    private float endTime;
    private System.Action onSuccess;
    private System.Action onFail;
    private float pulseTime;

    private void Awake()
    {
        Instance = this;
    }

    public void StartMinigame(System.Action successCallback, System.Action failCallback, float timeLimit)
    {
        onSuccess = successCallback;
        onFail = failCallback;
        value = 0f;
        active = true;
        endTime = Time.time + timeLimit;
        pulseTime = 0f;

        if (root != null) root.SetActive(true);
        if (fillBar != null) fillBar.fillAmount = 0f;
    }

    private void Update()
    {
        if (!active) return;

        if (Input.GetKeyDown(KeyCode.Space))
            value += pressBoost;

        value -= decay * Time.deltaTime;
        value = Mathf.Clamp01(value);

        if (fillBar != null)
            fillBar.fillAmount = value;

        // Пульс SPACE: чем ближе к заполнению — тем быстрее
        if (spacePrompt != null)
        {
            float speed = Mathf.Lerp(minPulseSpeed, maxPulseSpeed, value);
            pulseTime += Time.deltaTime * speed;

            float wave = 0.5f + 0.5f * Mathf.Sin(pulseTime * Mathf.PI * 2f);
            float scale = 1f + wave * (maxPulseScale - 1f);
            spacePrompt.transform.localScale = Vector3.one * scale;
        }

        if (value >= 1f)
        {
            active = false;
            if (root != null) root.SetActive(false);
            onSuccess?.Invoke();
        }
        else if (Time.time >= endTime)
        {
            active = false;
            if (root != null) root.SetActive(false);
            onFail?.Invoke();
        }
    }
}