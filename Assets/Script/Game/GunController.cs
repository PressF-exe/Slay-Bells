using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class GunController : MonoBehaviour
{
    public static GunController Instance;

    [Header("Ссылки")]
    public Animator gunAnimator;
    public GameObject gunRoot;
    public GameObject[] handsToHide;
    public Transform player;
    public Camera playerCamera;

    [Header("Иконка в инвентаре")]
    public Sprite gunIcon;

    [Header("Прицел")]
    public Image crosshair;
    public float crosshairPadding = 20f;

    [Header("Стрельба")]
    public KeyCode shootKey = KeyCode.Mouse0;
    public float cooldown = 10f;

    [Header("Триггеры аниматора")]
    public string takeTrigger = "GunTake";
    public string goBool = "IsWalking";
    public string shootTrigger = "GunShoot";

    [Header("Затемнение / сцена")]
    public Image fadeOverlay;
    public float fadeAlpha = 1f;
    public float fadeSpeed = 2f;
    [Tooltip("Имя сцены, которая загрузится после выстрела")]
    public string nextSceneName = "Game";

    private bool hasGun;
    private float nextShootTime;
    private bool cutsceneStarted;

    public bool HasGun => hasGun;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;
        if (playerCamera == null)
            playerCamera = Camera.main;
        if (gunRoot != null)
            gunRoot.SetActive(false);
        if (crosshair != null)
            crosshair.gameObject.SetActive(false);
    }

    public void PickUpGun()
    {
        if (hasGun) return;
        hasGun = true;
        nextShootTime = 0f;

        if (gunRoot != null)
            gunRoot.SetActive(true);

        if (handsToHide != null)
        {
            foreach (GameObject hand in handsToHide)
                if (hand != null) hand.SetActive(false);
        }

        if (Inventory.Instance != null)
        {
            Inventory.Instance.ClearAll();
            Inventory.Instance.SetGunEquipped(gunIcon);
        }

        if (crosshair != null)
            crosshair.gameObject.SetActive(true);

        if (gunAnimator != null && !string.IsNullOrEmpty(takeTrigger))
            gunAnimator.SetTrigger(takeTrigger);

        DisableEnemyScreamers();
    }

    private void DisableEnemyScreamers()
    {
        EnemyAI[] enemies = FindObjectsByType<EnemyAI>();
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy == null) continue;

            var screamer = enemy.GetComponent<EnemyScreamer>();
            if (screamer != null) screamer.enabled = false;

            var agent = enemy.GetComponent<UnityEngine.AI.NavMeshAgent>();
            if (agent != null && agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }
    }

    private void Update()
    {
        if (!hasGun) return;
        if (cutsceneStarted) return;

        if (gunAnimator != null && !string.IsNullOrEmpty(goBool))
        {
            bool moving = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A)
                || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);
            gunAnimator.SetBool(goBool, moving);
        }

        if (Time.time < nextShootTime) return;

        if (Input.GetKeyDown(shootKey))
            Shoot();
    }

    private bool IsCrosshairOnEnemy()
    {
        if (crosshair == null || playerCamera == null) return false;

        EnemyAI enemy = FindAnyObjectByType<EnemyAI>();
        if (enemy == null) return false;

        SpriteRenderer sr = enemy.GetComponentInChildren<SpriteRenderer>();
        if (sr == null) return false;

        Bounds b = sr.bounds;

        Vector3[] corners = new Vector3[8];
        corners[0] = new Vector3(b.min.x, b.min.y, b.min.z);
        corners[1] = new Vector3(b.min.x, b.min.y, b.max.z);
        corners[2] = new Vector3(b.min.x, b.max.y, b.min.z);
        corners[3] = new Vector3(b.min.x, b.max.y, b.max.z);
        corners[4] = new Vector3(b.max.x, b.min.y, b.min.z);
        corners[5] = new Vector3(b.max.x, b.min.y, b.max.z);
        corners[6] = new Vector3(b.max.x, b.min.y, b.min.z);
        corners[7] = new Vector3(b.max.x, b.max.y, b.max.z);

        float minX = float.MaxValue, maxX = float.MinValue;
        float minY = float.MaxValue, maxY = float.MinValue;
        bool anyInFront = false;

        foreach (Vector3 corner in corners)
        {
            Vector3 sp = playerCamera.WorldToScreenPoint(corner);
            if (sp.z <= 0f) continue;
            anyInFront = true;
            if (sp.x < minX) minX = sp.x;
            if (sp.x > maxX) maxX = sp.x;
            if (sp.y < minY) minY = sp.y;
            if (sp.y > maxY) maxY = sp.y;
        }

        if (!anyInFront) return false;

        Vector2 crosshairScreen = RectTransformUtility.WorldToScreenPoint(
            null, crosshair.rectTransform.position);

        return crosshairScreen.x >= minX - crosshairPadding
            && crosshairScreen.x <= maxX + crosshairPadding
            && crosshairScreen.y >= minY - crosshairPadding
            && crosshairScreen.y <= maxY + crosshairPadding;
    }

    private void Shoot()
    {
        nextShootTime = Time.time + cooldown;

        if (gunAnimator != null && !string.IsNullOrEmpty(shootTrigger))
            gunAnimator.SetTrigger(shootTrigger);

        if (IsCrosshairOnEnemy())
            StartCutscene();
    }

    private void StartCutscene()
    {
        cutsceneStarted = true;

        if (fadeOverlay != null)
            StartCoroutine(FadeRoutine());
        else
            OnFadeComplete();
    }

    private IEnumerator FadeRoutine()
    {
        Color c = fadeOverlay.color;
        while (c.a < fadeAlpha)
        {
            c.a = Mathf.MoveTowards(c.a, fadeAlpha, fadeSpeed * Time.deltaTime);
            fadeOverlay.color = c;
            yield return null;
        }

        OnFadeComplete();
    }

    private void OnFadeComplete()
    {
        EnemyAI enemy = FindAnyObjectByType<EnemyAI>();
        if (enemy != null)
        {
            var screamer = enemy.GetComponent<EnemyScreamer>();
            if (screamer != null) screamer.enabled = false;
            enemy.gameObject.SetActive(false);
        }

        SceneManager.LoadScene(nextSceneName);
    }
}