using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class ScreamerOverlay : MonoBehaviour
{
    public static ScreamerOverlay Instance;

    [Header("UI")]
    public GameObject root;
    public Image screamerImage;

    [Header("Кадры анимаций")]
    public Sprite[] lowHpFrames;
    public Sprite[] forkFrames;
    public Sprite[] baffFrames;

    [Header("Настройки")]
    public float frameRate = 12f;

    private Coroutine playingRoutine;

    private void Awake()
    {
        Instance = this;
        if (root != null) root.SetActive(false);
    }

    public void PlayLowHp(System.Action onFinished = null) => Play(lowHpFrames, onFinished);
    public void PlayFork(System.Action onFinished = null) => Play(forkFrames, onFinished);
    public void PlayBaff(System.Action onFinished = null) => Play(baffFrames, onFinished);

    // Показывает только первый кадр (заморозка) на время ожидания
    public void ShowFirstFrame(float duration, System.Action onFinished)
    {
        if (screamerImage == null || lowHpFrames == null || lowHpFrames.Length == 0)
        {
            onFinished?.Invoke();
            return;
        }

        if (root != null) root.SetActive(true);
        if (playingRoutine != null) StopCoroutine(playingRoutine);

        playingRoutine = StartCoroutine(ShowFirstFrameRoutine(duration, onFinished));
    }

    private IEnumerator ShowFirstFrameRoutine(float duration, System.Action onFinished)
    {
        screamerImage.sprite = lowHpFrames[0];
        yield return new WaitForSeconds(duration);
        playingRoutine = null;
        onFinished?.Invoke();
    }

    public void Hide()
    {
        if (playingRoutine != null)
        {
            StopCoroutine(playingRoutine);
            playingRoutine = null;
        }
        if (root != null) root.SetActive(false);
    }

    public void Play(Sprite[] frames, System.Action onFinished = null)
    {
        if (screamerImage == null || frames == null || frames.Length == 0)
        {
            onFinished?.Invoke();
            return;
        }

        if (root != null) root.SetActive(true);
        if (playingRoutine != null) StopCoroutine(playingRoutine);

        playingRoutine = StartCoroutine(PlayRoutine(frames, onFinished));
    }

    private IEnumerator PlayRoutine(Sprite[] frames, System.Action onFinished)
    {
        float delay = 1f / Mathf.Max(1f, frameRate);

        foreach (Sprite frame in frames)
        {
            if (frame != null)
                screamerImage.sprite = frame;
            yield return new WaitForSeconds(delay);
        }

        if (root != null) root.SetActive(false);
        playingRoutine = null;
        onFinished?.Invoke();
    }
}