using UnityEngine;
using UnityEngine.InputSystem;

public class FPSScript : MonoBehaviour
{
    [Header("Look Settings")]
    [Tooltip("New Input System uses raw deltas. Start low (e.g., 0.05 - 0.1)")]
    public float sensitivity = 0.1f;
    public Transform CameraAnchor;

    private float xRotation = 0f;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        transform.localPosition = Vector3.Lerp(transform.localPosition, CameraAnchor.localPosition, Time.deltaTime * 10f);
    }

    private void OnLook(InputValue value)
    {
        Vector2 lookInput = value.Get<Vector2>();

        float mouseX = lookInput.x * sensitivity;
        float mouseY = lookInput.y * sensitivity;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        if (transform.parent != null)
        {
            transform.parent.Rotate(Vector3.up * mouseX);
        }
    }
}