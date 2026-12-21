using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5.0f;
    public float runSpeed = 8.0f; // скорость при беге на Shift

    private CharacterController controller;
    private Vector3 spawnPosition;
    private float verticalSpeed;
    public bool IsRunning { get; private set; }

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        spawnPosition = transform.position;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        float horizontalInput = 0f;
        float verticalInput = 0f;

        if (Input.GetKey(KeyCode.A)) horizontalInput = -1f;
        if (Input.GetKey(KeyCode.D)) horizontalInput = 1f;
        if (Input.GetKey(KeyCode.W)) verticalInput = 1f;
        if (Input.GetKey(KeyCode.S)) verticalInput = -1f;

        Move(new Vector2(horizontalInput, verticalInput), Input.GetKey(KeyCode.LeftShift), Time.deltaTime);
    }

    private void Move(Vector2 input, bool wantsToRun, float deltaTime)
    {
        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 direction = transform.forward * input.y + transform.right * input.x;
        Vector3 velocity = direction * (wantsToRun ? runSpeed : moveSpeed);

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
        IsRunning = wantsToRun && input.sqrMagnitude > 0f && displacement.sqrMagnitude > 0.000001f;
    }
}
