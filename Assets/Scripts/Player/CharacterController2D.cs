
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class CharacterController2D : MonoBehaviour
{
    [Header("Movement Params")]
    public float runSpeed = 6.0f;
    public float jumpSpeed = 8.0f;
    public float gravityScale = 20.0f;

    private BoxCollider2D coll;
    private Rigidbody2D rb;

    private bool isGrounded = false;

    private void Awake()
    {
        coll = GetComponent<BoxCollider2D>();
        rb = GetComponent<Rigidbody2D>();

        rb.gravityScale = gravityScale;
    }

    private void FixedUpdate()
    {
        DialogueManager dialogueManager =
            DialogueManager.GetInstance();

        if (dialogueManager != null &&
            dialogueManager.ShouldLockPlayerMovement)
        {
            // Stop horizontal movement while screen dialogue is active.
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        UpdateIsGrounded();
        HandleHorizontalMovement();
        HandleJumping();
    }

    private void UpdateIsGrounded()
    {
        Bounds colliderBounds = coll.bounds;

        float colliderRadius =
            coll.size.x * 0.4f *
            Mathf.Abs(transform.localScale.x);

        Vector3 groundCheckPos =
            colliderBounds.min +
            new Vector3(
                colliderBounds.size.x * 0.5f,
                colliderRadius * 0.9f,
                0
            );

        Collider2D[] colliders =
            Physics2D.OverlapCircleAll(
                groundCheckPos,
                colliderRadius
            );

        isGrounded = false;

        if (colliders.Length > 0)
        {
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != coll)
                {
                    isGrounded = true;
                    break;
                }
            }
        }
    }

    private void HandleHorizontalMovement()
    {
        Vector2 moveDirection =
            InputManager.GetInstance().GetMoveDirection();

        rb.velocity = new Vector2(
            moveDirection.x * runSpeed,
            rb.velocity.y
        );
    }

    private void HandleJumping()
    {
        bool jumpPressed =
            InputManager.GetInstance().GetJumpPressed();

        if (isGrounded && jumpPressed)
        {
            isGrounded = false;

            rb.velocity = new Vector2(
                rb.velocity.x,
                jumpSpeed
            );
        }
    }
}
