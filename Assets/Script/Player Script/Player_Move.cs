
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4.5f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField]
    private Vector2 groundCheckSize = new Vector2(0.25f, 0.1f);

    [Header("Jump Power")]
    [SerializeField] private float minJumpPower = 25f;
    [SerializeField] private float maxJumpPower = 120f;
    [SerializeField] private float maxChargeTime = 0.7f;

    [Header("Jump Angle")]
    [SerializeField] private float minJumpAngle = 35f;
    [SerializeField] private float maxJumpAngle = 72f;

    [Header("Jump Buffer")]
    [SerializeField] private float jumpBufferTime = 0.12f;

    private bool slipLocked, wasSliding;
    private float slideSpeed;
    private float incomingX;
    private float incomingY;
    private readonly System.Collections.Generic.List<ContactPoint2D> contacts = new System.Collections.Generic.List<ContactPoint2D>(8);
    private Rigidbody2D rb;
    private SpriteRenderer sprite;
    private Animator anim;

    private enum PlayerState
    {
        Grounded,
        Charging,
        Airborne
    }

    private PlayerState currentState = PlayerState.Airborne;

    private float moveInput;
    private float jumpDirection;

    private float chargeTime;
    private float jumpPower;
    private float jumpAngle;

    private bool jumpRequested;


    private float jumpBufferCounter;
    private bool isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
    }

    void Start()
    {
        isGrounded = CheckGround();

        currentState = isGrounded
            ? PlayerState.Grounded
            : PlayerState.Airborne;
    }
    void Update()
    {
        if (Keyboard.current == null)
            return;

        if (slipLocked) { moveInput = 0f; jumpBufferCounter = 0f; UpdateAnimation(); return; }
        HandleInput();
        HandleJumpBuffer();

        switch (currentState)
        {
            case PlayerState.Grounded:
                HandleGrounded();
                break;

            case PlayerState.Charging:
                HandleCharging();
                break;

            case PlayerState.Airborne:
                break;
        }

        UpdateAnimation();
    }

    void HandleInput()
    {
        moveInput = 0f;

        if (Keyboard.current.aKey.isPressed ||
            Keyboard.current.leftArrowKey.isPressed)
        {
            moveInput = -1f;
        }
        else if (Keyboard.current.dKey.isPressed ||
                 Keyboard.current.rightArrowKey.isPressed)
        {
            moveInput = 1f;
        }

        if (currentState == PlayerState.Charging)
        {
            jumpDirection = moveInput;

            if (jumpDirection != 0f)
            {
                sprite.flipX = jumpDirection < 0f;
            }
        }
        else if (currentState == PlayerState.Grounded)
        {
            if (moveInput != 0f)
            {
                sprite.flipX = moveInput < 0f;
            }
        }
    }

    void HandleJumpBuffer()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpBufferCounter = jumpBufferTime;
        }

        if (Keyboard.current.spaceKey.wasReleasedThisFrame &&
            currentState != PlayerState.Charging)
        {
            jumpBufferCounter = 0f;
        }

        jumpBufferCounter = Mathf.Max(
            0f,
            jumpBufferCounter - Time.deltaTime
        );
    }

    void HandleGrounded()
    {
        if (jumpBufferCounter > 0f &&
            Keyboard.current.spaceKey.isPressed &&
            !jumpRequested)
        {
            StartCharging();
        }
    }

    void StartCharging()
    {
        currentState = PlayerState.Charging;

        chargeTime = 0f;
        jumpDirection = moveInput;

        jumpBufferCounter = 0f;
    }

    void HandleCharging()
    {
        jumpDirection = moveInput;

        if (jumpDirection != 0f)
        {
            sprite.flipX = jumpDirection < 0f;
        }

        if (Keyboard.current.spaceKey.isPressed)
        {
            chargeTime += Time.deltaTime;

            chargeTime = Mathf.Min(
                chargeTime,
                maxChargeTime
            );
        }

        if (Keyboard.current.spaceKey.wasReleasedThisFrame)
        {
            RequestJump();
        }
    }

    void RequestJump()
    {
        float chargeRatio = Mathf.Clamp01(
            chargeTime / maxChargeTime
        );

        jumpPower = Mathf.Lerp(
            minJumpPower,
            maxJumpPower,
            chargeRatio
        );

        jumpAngle = Mathf.Lerp(
            minJumpAngle,
            maxJumpAngle,
            chargeRatio
        );

        jumpRequested = true;
    }

    void FixedUpdate()
    {
        incomingX = rb.linearVelocity.x;
        incomingY = rb.linearVelocity.y;
        if (HandleSlip()) { incomingX = rb.linearVelocity.x; incomingY = rb.linearVelocity.y; return; }
        UpdateGroundState();

        if (jumpRequested)
        {
            ExecuteJump();
            return;
        }

        switch (currentState)
        {
            case PlayerState.Grounded:
                HandleMovement();
                break;

            case PlayerState.Charging:
                StopMovement();
                break;

            case PlayerState.Airborne:
                break;
        }
    }

    // 45 degrees inclusive; contacts within five degrees of vertical are walls.
    const float SteepY = 0.7071078f, WallY = 0.08716f;

    bool HandleSlip()
    {
        rb.GetContacts(contacts);
        // Hysteresis: start at 45 degrees, continue until within two degrees of level.
        float flatY = Mathf.Cos(2f * Mathf.Deg2Rad);
        bool supported = false, steep = false;
        Vector2 n = Vector2.zero;
        foreach (var c in contacts)
        {
            if ((groundLayer.value & (1 << c.collider.gameObject.layer)) == 0) continue;
            var normal = c.normal;
            if (IsWalkableContact(c) && (!slipLocked || normal.y >= flatY)) supported = true;
            else if (normal.y > WallY && (slipLocked ? normal.y < flatY : normal.y <= SteepY) && (!steep || normal.y > n.y))
            { n = normal; steep = true; }
        }
        if (supported)
        {
            wasSliding = false;
            if (slipLocked) { slipLocked = false; Land(); }
            return false;
        }
        if (steep)
        {
            Vector2 down = new Vector2(n.y, -n.x) * Mathf.Sign(n.x);
            if (!wasSliding) slideSpeed = Mathf.Max(0f, Vector2.Dot(rb.linearVelocity, down));
            float accel = Mathf.Max(0f, Vector2.Dot(Physics2D.gravity * rb.gravityScale, down));
            // Enforce downhill motion even on high-friction block materials.
            slideSpeed = Mathf.Min(slideSpeed + accel * Time.fixedDeltaTime, 25f);
            rb.linearVelocity = down * slideSpeed;
            slipLocked = true;
        }
        wasSliding = steep;
        if (!slipLocked) return false;
        currentState = PlayerState.Airborne;
        isGrounded = jumpRequested = false;
        chargeTime = jumpBufferCounter = moveInput = 0f;
        return true;
    }

    bool IsWalkableContact(ContactPoint2D c)
    {
        return (groundLayer.value & (1 << c.collider.gameObject.layer)) != 0
            && c.normal.y > SteepY
            && Vector2.Dot(rb.linearVelocity, c.normal) <= 0.1f;
    }

    bool CheckGround()
    {
        rb.GetContacts(contacts);
        foreach (var c in contacts)
            if (IsWalkableContact(c)) return true;
        return false;
    }

    void UpdateGroundState()
    {
        bool groundDetected = CheckGround();

        if (currentState == PlayerState.Airborne)
        {
            if (groundDetected) Land();
        }
        else
        {
            if (!groundDetected)
            {
                currentState = PlayerState.Airborne;
                jumpRequested = false;
                chargeTime = 0f;
            }
        }

        isGrounded = currentState == PlayerState.Grounded ||
                     currentState == PlayerState.Charging;
    }

    void Land()
    {
        currentState = PlayerState.Grounded;



        chargeTime = 0f;
        jumpRequested = false;

        isGrounded = true;
    }

    void HandleMovement()
    {
        rb.linearVelocity = new Vector2(
            moveInput * moveSpeed,
            rb.linearVelocity.y
        );
    }

    void StopMovement()
    {
        rb.linearVelocity = new Vector2(
            0f,
            rb.linearVelocity.y
        );
    }

    void ExecuteJump()
    {
        rb.linearVelocity = Vector2.zero;

        float angleRad = jumpAngle * Mathf.Deg2Rad;

        Vector2 direction = new Vector2(
            jumpDirection * Mathf.Cos(angleRad),
            Mathf.Sin(angleRad)
        );

        rb.AddForce(
            direction * jumpPower,
            ForceMode2D.Impulse
        );

        currentState = PlayerState.Airborne;

        incomingX = rb.linearVelocity.x;
        incomingY = rb.linearVelocity.y;

        isGrounded = false;

        jumpRequested = false;
        jumpBufferCounter = 0f;
        chargeTime = 0f;
    }

    void OnCollisionEnter2D(Collision2D collision) => BounceOffSide(collision);
    void OnCollisionStay2D(Collision2D collision) => BounceOffSide(collision);

    void BounceOffSide(Collision2D collision)
    {
        if (currentState != PlayerState.Airborne || Mathf.Abs(incomingX) < 0.01f) return;
        for (Transform t = collision.collider.transform; t != null; t = t.parent)
            if (t.GetComponent("NoWallBounce2D") != null) return;
        for (int i = 0; i < collision.contactCount; i++)
        {
            var normal = collision.GetContact(i).normal;
            if (Mathf.Abs(normal.y) > WallY || incomingX * normal.x >= 0f) continue;
            var v = rb.linearVelocity;
            // Reconstruct free-flight velocity: the wall solver can erase X and apply friction to Y.
            float dt = Time.fixedDeltaTime;
            float damping = 1f / (1f + rb.linearDamping * dt);
            Vector2 flight = (new Vector2(incomingX, incomingY)
                + Physics2D.gravity * (rb.gravityScale * dt)) * damping;
            v.x = -flight.x;
            bool sideOnly = true;
            rb.GetContacts(contacts);
            foreach (var c in contacts)
                if (Mathf.Abs(c.normal.y) > WallY) { sideOnly = false; break; }
            if (sideOnly) v.y = flight.y; // Keep the solver's Y at floor/ceiling corners.
            rb.linearVelocity = v;
            sprite.flipX = v.x < 0f;
            incomingX = 0f;
            break;
        }
    }

    void UpdateAnimation()
    {
        bool isRunning =
            currentState == PlayerState.Grounded &&
            moveInput != 0f;

        anim.SetBool("Run_bool", isRunning);
    }

    void OnDrawGizmos()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = isGrounded
            ? Color.green
            : Color.red;

        Gizmos.DrawWireCube(
            groundCheck.position,
            groundCheckSize
        );
    }
}








