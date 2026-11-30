using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Objetivo")]
    public Transform target;
    public Vector3 targetOffset = new Vector3(0f, 0.8f, 0f);

    [Header("Distancia")]
    public float distance = 4f;
    public float minDistance = 0.6f;

    [Header("Rotación con mouse")]
    public float mouseSensitivity = 0.15f;
    public float minPitch = -20f;
    public float maxPitch = 60f;

    [Header("Suavizado y colisión")]
    public float followSmooth = 12f;
    public LayerMask collisionMask = ~0;   // desmarca Player y Hunter
    public float collisionRadius = 0.25f;

    public bool lockCursor = true;

    float yaw, pitch = 15f, currentDistance;
    Vector3 smoothedPivot;

    void Start()
    {
        if (target)
        {
            yaw = target.eulerAngles.y;
            smoothedPivot = target.position + targetOffset;
        }
        currentDistance = distance;
        SetCursorLocked(lockCursor);
    }

    void LateUpdate()
    {
        if (!target) return;

        Vector2 look = ReadLook();
        yaw += look.x;
        pitch -= look.y;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Vector3 pivot = target.position + targetOffset;
        smoothedPivot = Vector3.Lerp(smoothedPivot, pivot, 1f - Mathf.Exp(-followSmooth * Time.deltaTime));

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 dir = rot * Vector3.back;

        // Evitar atravesar paredes
        float wanted = distance;
        if (Physics.SphereCast(smoothedPivot, collisionRadius, dir, out RaycastHit hit, distance,
                               collisionMask, QueryTriggerInteraction.Ignore))
            wanted = Mathf.Max(minDistance, hit.distance);

        currentDistance = wanted < currentDistance ? wanted
                        : Mathf.Lerp(currentDistance, wanted, 5f * Time.deltaTime);

        transform.position = smoothedPivot + dir * currentDistance;
        transform.rotation = rot;

        if (EscapePressed()) SetCursorLocked(false);
    }

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    Vector2 ReadLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return Vector2.zero;
#if ENABLE_INPUT_SYSTEM
        return Mouse.current != null ? Mouse.current.delta.ReadValue() * mouseSensitivity : Vector2.zero;
#else
        return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * mouseSensitivity * 10f;
#endif
    }

    bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}