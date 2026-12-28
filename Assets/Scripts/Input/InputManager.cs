
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class InputManager : MonoBehaviour
{
    private Vector2 moveDirection = Vector2.zero;
    private bool jumpPressed = false;
    private bool interactPressed = false;

    private bool submitPressed = false;
    private bool submitHeld = false;

    private static InputManager instance;

    private bool movementInputBlocked = false;
    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.LogError("Found more than one Input Manager in the scene.");
            Destroy(gameObject);
            return;
        }

        instance = this;
    }

    public static InputManager GetInstance()
    {
        return instance;
    }
    public void SetMovementInputBlocked(bool blocked)
    {
        movementInputBlocked = blocked;

        if (blocked)
        {
            moveDirection = Vector2.zero;
            jumpPressed = false;
        }
    }

    public void MovePressed(InputAction.CallbackContext context)
    {
        if (movementInputBlocked)
        {
            moveDirection = Vector2.zero;
            return;
        }

        if (context.performed || context.canceled)
        {
            moveDirection = context.ReadValue<Vector2>();
        }
    }

    public void JumpPressed(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            jumpPressed = true;
        }
        else if (context.canceled)
        {
            jumpPressed = false;
        }
    }

    public void InteractButtonPressed(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            interactPressed = true;
        }
        else if (context.canceled)
        {
            interactPressed = false;
        }
    }

    public void SubmitPressed(InputAction.CallbackContext context)
    {
        if (context.performed)
        {
            // Register only the first press until the key is released.
            if (!submitHeld)
            {
                submitHeld = true;
                submitPressed = true;
            }
        }
        else if (context.canceled)
        {
            submitHeld = false;
        }
    }

    public Vector2 GetMoveDirection()
    {
        return movementInputBlocked ? Vector2.zero : moveDirection;
    }

    public bool GetJumpPressed()
    {
        if (movementInputBlocked)
        {
            jumpPressed = false;
            return false;
        }

        bool result = jumpPressed;
        jumpPressed = false;
        return result;
    }

    public bool GetInteractPressed()
    {
        bool result = interactPressed;
        interactPressed = false;
        return result;
    }

    // Returns and consumes one submit press.
    public bool GetSubmitPressed()
    {
        bool result = submitPressed;
        submitPressed = false;
        return result;
    }

    public bool IsSubmitHeld()
    {
        return submitHeld;
    }

    // Discards a pending press without changing whether the key is held.
    public void ClearSubmitPressed()
    {
        submitPressed = false;
    }

    public void RegisterSubmitPressed()
    {
        ClearSubmitPressed();
    }
}
