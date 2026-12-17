using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class ButtonWobble : MonoBehaviour, IPointerDownHandler
{
    [Header("Покачивание")]
    public float wobbleAngle = 8f;
    public float wobbleDuration = 0.3f;

    [Header("Звук")]
    public AudioSource audioSource;
    public AudioClip clickSound;

    [Header("Переход")]
    public SceneLoader sceneLoader;

    private Quaternion startRot;
    private Coroutine wobbleCoroutine;

    void Awake()
    {
        startRot = transform.localRotation;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        PlayWobble();
    }

    public void PlayWobble()
    {
        if (audioSource != null && clickSound != null)
        {
            audioSource.PlayOneShot(clickSound);
        }

        if (wobbleCoroutine != null)
        {
            StopCoroutine(wobbleCoroutine);
        }
        wobbleCoroutine = StartCoroutine(WobbleRoutine());
    }

    IEnumerator WobbleRoutine()
    {
        transform.localRotation = startRot;
        Quaternion targetRot = startRot * Quaternion.Euler(0, 0, wobbleAngle);

        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / (wobbleDuration / 2);
            transform.localRotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }

        t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / (wobbleDuration / 2);
            transform.localRotation = Quaternion.Slerp(targetRot, startRot, t);
            yield return null;
        }

        transform.localRotation = startRot;
        wobbleCoroutine = null;

        if (sceneLoader != null)
        {
            sceneLoader.DoAction();
        }
    }
}