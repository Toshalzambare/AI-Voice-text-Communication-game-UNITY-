using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    private PlayerControls playerControls;
    private Camera mainCamera;
    private PushToTalk3DButton pressedButton = null; // Remembers if a push-to-talk button is being held

    private void Awake()
    {
        playerControls = new PlayerControls();
        mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        playerControls.Player.Enable();
        playerControls.Player.Click.started += OnPointerDown; // Listen for press
        playerControls.Player.Click.canceled += OnPointerUp;   // Listen for release
    }

    private void OnDisable()
    {
        playerControls.Player.Click.started -= OnPointerDown;
        playerControls.Player.Click.canceled -= OnPointerUp;
        playerControls.Player.Disable();
    }

    private void OnPointerDown(InputAction.CallbackContext context)
    {
        if (Cursor.lockState == CursorLockMode.Locked) return;

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            // First, check if we hit a push-to-talk button
            PushToTalk3DButton pushToTalk = hit.collider.GetComponent<PushToTalk3DButton>();
            if (pushToTalk != null)
            {
                pushToTalk.OnPointerDownEvent.Invoke();
                pressedButton = pushToTalk; // Remember it was pressed
                return; // Stop here
            }

            // If not, check if we hit a simple clickable button
            Interactable3DButton clickable = hit.collider.GetComponent<Interactable3DButton>();
            if (clickable != null)
            {
                // For simple buttons, we fire the event immediately on press
                clickable.OnButtonClicked.Invoke();
            }
        }
    }

    private void OnPointerUp(InputAction.CallbackContext context)
    {
        // If we were holding a push-to-talk button, invoke its "Up" event
        if (pressedButton != null)
        {
            pressedButton.OnPointerUpEvent.Invoke();
            pressedButton = null;
        }
    }
}