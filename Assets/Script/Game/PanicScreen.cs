using UnityEngine;
using UnityEngine.UI;

public class PanicScreen : MonoBehaviour
{
    [Header("UI")]
    public Image vignetteImage;
    public Image heartbeatImage;
    public Image hpFill;

    [Header("Настройки")]
    public float maxAlpha = 0.65f;
    public float minPulseSpeed = 1.5f;
    public float maxPulseSpeed = 8f;
    public float minHeartScale = 1f;
    public float maxHeartScale = 1.4f;

    private float pulseTime;

    private void Start()
    {
        if (vignetteImage == null)
            vignetteImage = GetComponent<Image>();
        if (vignetteImage != null)
        {
            Color c = vignetteImage.color;
            c.a = 0f;
            vignetteImage.color = c;
        }

        if (heartbeatImage != null)
        {
            heartbeatImage.transform.localScale = Vector3.one * minHeartScale;
            Color hc = heartbeatImage.color;
            hc.a = 1f;
            heartbeatImage.color = hc;
        }
    }

    private void Update()
    {
        float panic = PlayerHealth.Instance != null ? PlayerHealth.Instance.panic : 0f;

        if (hpFill != null && PlayerHealth.Instance != null)
        {
            hpFill.fillAmount = PlayerHealth.Instance.maxHp > 0f
                ? PlayerHealth.Instance.currentHp / PlayerHealth.Instance.maxHp
                : 0f;
        }

        if (vignetteImage != null)
        {
            Color c = vignetteImage.color;
            c.a = Mathf.Lerp(c.a, panic * maxAlpha, Time.deltaTime * 5f);
            vignetteImage.color = c;
        }

        if (heartbeatImage != null)
        {
            float speed = Mathf.Lerp(minPulseSpeed, maxPulseSpeed, panic);
            pulseTime += Time.deltaTime * speed;

            float wave = 0.5f + 0.5f * Mathf.Sin(pulseTime * Mathf.PI * 2f);
            float amplitude = Mathf.Lerp(0.05f, maxHeartScale - minHeartScale, panic);
            float scale = minHeartScale + wave * amplitude;

            heartbeatImage.transform.localScale = Vector3.one * scale;
        }
    }
}