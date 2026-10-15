
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float minJumpPower = 30f;
    [SerializeField] private float maxJumpPower = 100f;
    [SerializeField] private float maxChargeTime = 1.5f;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.25f, 0.1f);

    private SpriteRenderer sprite;
    private Animator anim;
    private Rigidbody2D rb;

    private float chargeTime = 0f;
    private bool isCharging = false;
    private bool jumpRequested = false;

    private float jumpPower;
    private bool isGrounded;
    private float moveInput;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        rb = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        moveInput = 0f;

        if (Keyboard.current == null)
        {
            return;
        }

        if ((Keyboard.current.aKey.isPressed ||
             Keyboard.current.leftArrowKey.isPressed) &&
             !isCharging && isGrounded)
        {
            moveInput = -1f;
        }
        else if ((Keyboard.current.dKey.isPressed ||
                  Keyboard.current.rightArrowKey.isPressed) &&
                  !isCharging && isGrounded)
        {
            moveInput = 1f;
        }

        if (moveInput != 0f)
        {
            anim.SetBool("Run_bool", true);
        }
        else
        {
            anim.SetBool("Run_bool", false);
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame && isGrounded)
        {
            isCharging = true;
            chargeTime = 0f;
        }

        if (isCharging && Keyboard.current.spaceKey.isPressed && isGrounded)
        {
            chargeTime += Time.deltaTime;
            chargeTime = Mathf.Min(chargeTime, maxChargeTime);
        }

        if (isCharging && Keyboard.current.spaceKey.wasReleasedThisFrame)
        {
            isCharging = false;

            float chargeRatio = chargeTime / maxChargeTime;

            jumpPower = Mathf.Lerp(
                minJumpPower,
                maxJumpPower,
                chargeRatio
            );

            jumpRequested = true;
        }

        if (moveInput != 0f)
        {
            sprite.flipX = moveInput < 0f;
        }
    }

    void OnDrawGizmos()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = isGrounded ? Color.green : Color.red;

        Gizmos.DrawWireCube(
            groundCheck.position,
            groundCheckSize
        );
    }

    void FixedUpdate()
    {
        if (jumpRequested)
        {
            rb.AddForce(
                Vector2.up * jumpPower,
                ForceMode2D.Impulse
            );

            jumpPower = 0f;
            jumpRequested = false;
        }

        Collider2D hit = Physics2D.OverlapBox(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        );

        isGrounded = hit != null;

        if (isGrounded && !isCharging)
        {
            rb.linearVelocity = new Vector2(
                moveInput * moveSpeed,
                rb.linearVelocity.y
            );
        }
    }
}









