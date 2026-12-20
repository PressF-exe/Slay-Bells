using UnityEngine;
using UnityEngine.UI;

public class DetectionEye : MonoBehaviour
{
    [Header("Спрайты состояний")]
    public Sprite spriteHidden;
    public Sprite spriteSuspicious;
    public Sprite spriteSpotted;

    [Header("Настройки")]
    public float fadeSpeed = 5f;

    private Image image;
    private EnemyAI enemy;
    private float targetAlpha = 0f;

    void Start()
    {
        image = GetComponent<Image>();
        enemy = FindAnyObjectByType<EnemyAI>();

        if (image != null)
        {
            image.sprite = spriteHidden;
            image.color = new Color(1, 1, 1, 0);
        }
    }

    void Update()
    {
        if (enemy == null || image == null) return;

        EnemyState state = enemy.CurrentState;

        Sprite targetSprite = spriteHidden;
        targetAlpha = 0f;

        if (state == EnemyState.Suspicious)
        {
            targetSprite = spriteSuspicious;
            targetAlpha = 1f;
        }
        else if (state == EnemyState.Chase)
        {
            targetSprite = spriteSpotted;
            targetAlpha = 1f;
        }
        else if (state == EnemyState.Search)
        {
            targetSprite = spriteSuspicious;
            targetAlpha = 0.7f;
        }

        image.sprite = targetSprite;

        Color c = image.color;
        c.a = Mathf.MoveTowards(c.a, targetAlpha, fadeSpeed * Time.deltaTime);
        image.color = c;
    }
}