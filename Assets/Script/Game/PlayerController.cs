using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5.0f;
    public float runSpeed = 8.0f;

    [Header("Crouch (Приседание)")]
    [Tooltip("Скорость движения в приседе")]
    public float crouchSpeed = 2.5f;
    [Tooltip("Во сколько раз уменьшается высота капсулы в приседе (0.5 = вдвое ниже)")]
    [Range(0.35f, 0.95f)]
    public float crouchHeightMultiplier = 0.55f;
    [Tooltip("Скорость плавного перехода присед/вставание")]
    public float crouchTransitionSpeed = 8f;
    [Tooltip("Клавиша приседания")]
    public KeyCode crouchKey = KeyCode.LeftControl;
    [Tooltip("Слои препятствий, мешающих встать (стены/потолок)")]
    public LayerMask ceilingMask = 1;

    [Header("Camera")]
    [Tooltip("Объект-родитель камеры (тот, который вращает CameraController)")]
    public Transform cameraPivot;

    [Header("Паника")]
    [Tooltip("Минимальный множитель скорости при максимальной панике")]
    [Range(0.1f, 1f)]
    public float minPanicSpeedMultiplier = 0.55f;

    private CharacterController controller;
    private Vector3 spawnPosition;
    private float verticalSpeed;

    private float standingHeight;
    private Vector3 standingCenter;
    private Vector3 cameraStandLocalPos;

    private bool wantsToCrouch;
    private bool isCrouching;

    private PlayerHealth health;

    public bool IsRunning { get; private set; }
    public bool IsCrouching => isCrouching;

    public Vector3 FeetPosition
    {
        get
        {
            if (controller == null)
                controller = GetComponent<CharacterController>();
            if (controller == null)
                return transform.position;
            return transform.position + controller.center
                - Vector3.up * (controller.height * 0.5f);
        }
    }

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        spawnPosition = transform.position;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        standingHeight = controller.height;
        standingCenter = controller.center;

        health = GetComponent<PlayerHealth>();

        if (cameraPivot == null)
        {
            var camCtrl = GetComponentInChildren<CameraController>();
            if (camCtrl == null)
                camCtrl = GetComponentInParent<CameraController>();
            if (camCtrl != null)
                cameraPivot = camCtrl.transform.parent != null
                    ? camCtrl.transform.parent
                    : camCtrl.transform;
        }

        if (cameraPivot != null)
            cameraStandLocalPos = cameraPivot.localPosition;

        isCrouching = false;
        wantsToCrouch = false;
    }

    private void Update()
    {
        if (health != null && health.IsDead) return;

        float horizontalInput = 0f;
        float verticalInput = 0f;

        if (Input.GetKey(KeyCode.A)) horizontalInput = -1f;
        if (Input.GetKey(KeyCode.D)) horizontalInput = 1f;
        if (Input.GetKey(KeyCode.W)) verticalInput = 1f;
        if (Input.GetKey(KeyCode.S)) verticalInput = -1f;

        bool wantsRun = Input.GetKey(KeyCode.LeftShift) && !isCrouching;

        UpdateCrouch(Time.deltaTime);
        Move(new Vector2(horizontalInput, verticalInput), wantsRun, Time.deltaTime);
    }

    private void UpdateCrouch(float deltaTime)
    {
        bool holdCrouch = Input.GetKey(crouchKey);

        if (holdCrouch)
        {
            wantsToCrouch = true;
        }
        else if (wantsToCrouch)
        {
            if (!IsBlockedAbove())
                wantsToCrouch = false;
        }

        isCrouching = wantsToCrouch;

        float targetHeight = wantsToCrouch
            ? standingHeight * crouchHeightMultiplier
            : standingHeight;

        if (Mathf.Abs(controller.height - targetHeight) > 0.001f)
        {
            float newHeight = Mathf.MoveTowards(controller.height, targetHeight,
                crouchTransitionSpeed * deltaTime);

            float delta = controller.height - newHeight;
            controller.height = newHeight;
            controller.center = new Vector3(
                standingCenter.x,
                standingCenter.y - delta * 0.5f,
                standingCenter.z);
        }

        if (cameraPivot != null)
        {
            Vector3 p = cameraStandLocalPos;
            p.y = cameraStandLocalPos.y - (standingHeight - controller.height) * 0.9f;
            cameraPivot.localPosition = p;
        }
    }

    private bool IsBlockedAbove()
    {
        float radius = controller.radius * 0.95f;
        Vector3 bottom = transform.position + controller.center
            - Vector3.up * (controller.height * 0.5f - radius);
        Vector3 top = bottom + Vector3.up * (standingHeight - radius * 2f);

        return Physics.CheckCapsule(
            bottom + Vector3.up * radius,
            top,
            radius,
            ceilingMask,
            QueryTriggerInteraction.Ignore);
    }

    private void Move(Vector2 input, bool wantsToRun, float deltaTime)
    {
        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 direction = transform.forward * input.y + transform.right * input.x;

        float panicSlow = health != null
            ? Mathf.Lerp(1f, minPanicSpeedMultiplier, health.Panic)
            : 1f;

        float speed = isCrouching ? crouchSpeed : (wantsToRun ? runSpeed : moveSpeed);
        speed *= panicSlow;

        Vector3 velocity = direction * speed;

        verticalSpeed = controller.isGrounded ? -2f : verticalSpeed - 9.81f * deltaTime;
        velocity.y = verticalSpeed;

        Vector3 previousPosition = transform.position;
        CollisionFlags collision = controller.Move(velocity * deltaTime);
        if ((collision & CollisionFlags.Below) != 0)
            verticalSpeed = -2f;

        if (transform.position.y < spawnPosition.y - 5f)
        {
            controller.enabled = false;
            transform.position = spawnPosition;
            controller.enabled = true;
            verticalSpeed = 0f;
            IsRunning = false;
            return;
        }

        Vector3 displacement = transform.position - previousPosition;
        displacement.y = 0f;
        IsRunning = wantsToRun && !isCrouching && input.sqrMagnitude > 0f
            && displacement.sqrMagnitude > 0.000001f;
    }
}