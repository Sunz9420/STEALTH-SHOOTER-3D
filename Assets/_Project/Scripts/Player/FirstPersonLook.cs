using UnityEngine;
using UnityEngine.InputSystem;

public class FirstPersonLook : MonoBehaviour
{
    [Header("Camera & Sensitivity")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private float sensitivity = 0.08f;

    [Header("Vertical Look Clamp")]
    [SerializeField] private float minPitch = -55f;
    [SerializeField] private float maxPitch = 75f;

    private float pitch;
    private Vector2 lookDelta;

    private void Awake()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void Start()
    {
        LockCursor(!StartMenuUI.IsTitleScreenActive);
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            LockCursor(false);
        }

        if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked)
        {
            lookDelta = Vector2.zero;
            return;
        }

        lookDelta = Mouse.current.delta.ReadValue();
    }

    private void LateUpdate()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        float mouseX = lookDelta.x * sensitivity;
        float mouseY = lookDelta.y * sensitivity;

        transform.Rotate(Vector3.up * mouseX, Space.World);

        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        lookDelta = Vector2.zero;
    }

    private void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
