using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(CharacterController))]
public class FoxController : MonoBehaviour
{
    [Header("Movimiento")]
    public float walkSpeed = 4f;
    public float runSpeed = 7f;
    public float rotationSpeed = 12f;
    public float gravity = -20f;
    public float jumpHeight = 1.0f;

    [Header("Referencias")]
    public Transform cameraTransform;   // si está vacío usa Camera.main
    public Animator animator;           // opcional

    public bool IsRunning { get; private set; }
    public bool IsHidden => hideCount > 0 && !IsRunning;
    [HideInInspector] public bool canMove = true;

    CharacterController controller;
    float verticalVelocity;
    int hideCount;
    bool animHasSpeed;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
        if (!animator) animator = GetComponentInChildren<Animator>();
        animHasSpeed = HasParam(animator, "Speed");
    }

    void Update()
    {
        Vector2 input = canMove ? ReadMove() : Vector2.zero;
        bool runHeld = canMove && ReadRun();
        bool jump = canMove && ReadJump();

        // Dirección relativa a la cámara
        Vector3 camForward = cameraTransform ? cameraTransform.forward : Vector3.forward;
        Vector3 camRight = cameraTransform ? cameraTransform.right : Vector3.right;
        camForward.y = 0f; camRight.y = 0f;
        camForward.Normalize(); camRight.Normalize();

        Vector3 move = camForward * input.y + camRight * input.x;
        if (move.sqrMagnitude > 1f) move.Normalize();

        IsRunning = runHeld && move.sqrMagnitude > 0.01f;
        float speed = IsRunning ? runSpeed : walkSpeed;

        // Girar hacia donde camina
        if (move.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(move);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        // Gravedad y salto
        if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
        if (jump && controller.isGrounded) verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = move * speed + Vector3.up * verticalVelocity;
        controller.Move(velocity * Time.deltaTime);

        if (animHasSpeed) animator.SetFloat("Speed", move.magnitude * speed, 0.1f, Time.deltaTime);
    }

    public void EnterHidingSpot() => hideCount++;
    public void ExitHidingSpot() => hideCount = Mathf.Max(0, hideCount - 1);

    Vector2 ReadMove()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return Vector2.zero;
        float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1f : 0f) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1f : 0f);
        float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1f : 0f) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1f : 0f);
        return new Vector2(x, y);
#else
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
    }

    bool ReadRun()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.leftShiftKey.isPressed;
#else
        return Input.GetKey(KeyCode.LeftShift);
#endif
    }

    bool ReadJump()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Space);
#endif
    }

    static bool HasParam(Animator a, string name)
    {
        if (!a || a.runtimeAnimatorController == null) return false;
        foreach (var p in a.parameters) if (p.name == name) return true;
        return false;
    }
}