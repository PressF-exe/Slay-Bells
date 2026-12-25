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

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip lowHpScreamClip;
    public AudioClip forkScreamClip;
    public AudioClip baffScreamClip;

    [Header("Настройки")]
    public float frameRate = 12f;

    private Coroutine playingRoutine;

    private void Awake()
    {
        Instance = this;
        if (root != null) root.SetActive(false);
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    public void PlayLowHp(System.Action onFinished = null)
    {
        PlaySound(lowHpScreamClip);
        Play(lowHpFrames, onFinished);
    }

    public void PlayFork(System.Action onFinished = null)
    {
        PlaySound(forkScreamClip);
        Play(forkFrames, onFinished);
    }

    public void PlayBaff(System.Action onFinished = null)
    {
        PlaySound(baffScreamClip);
        Play(baffFrames, onFinished);
    }

    // Показывает только первый кадр на время ожидания (для 5-секундного окна)
    public void ShowFirstFrame(float duration, System.Action onFinished)
    {
        if (screamerImage == null || lowHpFrames == null || lowHpFrames.Length == 0)
        {
            onFinished?.Invoke();
            return;
        }

        if (root != null) root.SetActive(true);

        if (playingRoutine != null)
            StopCoroutine(playingRoutine);

        playingRoutine = StartCoroutine(ShowFirstFrameRoutine(duration, onFinished));
    }

    private IEnumerator ShowFirstFrameRoutine(float duration, System.Action onFinished)
    {
        screamerImage.sprite = lowHpFrames[0];
        yield return new WaitForSeconds(duration);
        playingRoutine = null;
        onFinished?.Invoke();
    }

    public void Play(Sprite[] frames, System.Action onFinished = null)
    {
        if (screamerImage == null || frames == null || frames.Length == 0)
        {
            onFinished?.Invoke();
            return;
        }

        if (root != null) root.SetActive(true);

        if (playingRoutine != null)
            StopCoroutine(playingRoutine);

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

    private void PlaySound(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;
        audioSource.PlayOneShot(clip);
    }
}