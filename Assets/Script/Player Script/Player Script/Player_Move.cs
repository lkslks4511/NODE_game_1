
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4.5f;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private Vector2 groundCheckSize = new Vector2(0.25f, 0.1f);

    [Header("Jump Power")]
    [SerializeField] private float minJumpPower = 25f;
    [SerializeField] private float maxJumpPower = 120f;
    [SerializeField] private float maxChargeTime = 0.7f;

    [Header("Jump Angle")]
    [SerializeField] private float minJumpAngle = 35f;
    [SerializeField] private float maxJumpAngle = 72f;

    [Header("Jump Buffer")]
    [SerializeField] private float jumpBufferTime = 0.12f;

    [Header("Wind Settings")]
    [SerializeField] private WindManager[] windManagers;

    [SerializeField] private float groundWindMultiplier = 0.5f;
    [SerializeField] private float airWindMultiplier = 2f;
    [SerializeField] private float airWindGrowth = 0.5f;
    [SerializeField] private float maxAirWindMultiplier = 5f;

    [Header("Underwater Settings")]
    [SerializeField] private float underwaterGravityScale = 1.0f;
    [SerializeField] private float underwaterMaxJumpPower = 100f;

    private float normalGravityScale;
    private float normalMaxJumpPower;

    private Collider2D playerCollider;
    private float airTime;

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
    private bool hasLeftGround;
    private bool jumpLaunched;
    private float jumpBufferCounter;
    private bool isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        playerCollider = GetComponent<Collider2D>();

        // 일반 구간의 기본값 저장
        normalGravityScale = rb.gravityScale;
        normalMaxJumpPower = maxJumpPower;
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
                sprite.flipX = jumpDirection < 0f;
        }
        else if (currentState == PlayerState.Grounded)
        {
            if (moveInput != 0f)
                sprite.flipX = moveInput < 0f;
        }
    }

    void HandleJumpBuffer()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            jumpBufferCounter = jumpBufferTime;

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
            sprite.flipX = jumpDirection < 0f;

        if (Keyboard.current.spaceKey.isPressed)
        {
            chargeTime += Time.deltaTime;

            chargeTime = Mathf.Min(
                chargeTime,
                maxChargeTime
            );
        }

        if (Keyboard.current.spaceKey.wasReleasedThisFrame ||
            chargeTime >= maxChargeTime)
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
                ApplyAirWind();
                break;
        }
    }

    bool CheckGround()
    {
        if (groundCheck == null)
            return false;

        Collider2D hit = Physics2D.OverlapBox(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        );

        return hit != null;
    }


    void UpdateGroundState()
    {
        bool groundDetected = CheckGround();

        if (currentState == PlayerState.Airborne)
        {
            if (jumpLaunched)
            {
                if (!groundDetected)
                    hasLeftGround = true;

                if (hasLeftGround &&
                    groundDetected &&
                    rb.linearVelocity.y <= 0f)
                {
                    Land();
                }
            }
            else if (groundDetected &&
                     rb.linearVelocity.y <= 0f)
            {
                Land();
            }
        }
        else
        {
            if (!groundDetected)
            {
                currentState = PlayerState.Airborne;
                jumpRequested = false;
                chargeTime = 0f;
                airTime = 0f;
            }
        }

        isGrounded = currentState == PlayerState.Grounded ||
                     currentState == PlayerState.Charging;
    }

    void Land()
    {
        currentState = PlayerState.Grounded;

        jumpLaunched = false;
        hasLeftGround = false;

        chargeTime = 0f;
        jumpRequested = false;

        airTime = 0f;

        isGrounded = true;
    }

    void HandleMovement()
    {
    WindManager activeWindManager = GetActiveWindManager();

    float windForce = 0f;

    if (activeWindManager != null)
        windForce = activeWindManager.GetWindForce(playerCollider);

    float finalWind = windForce * groundWindMultiplier;

    rb.linearVelocity = new Vector2(
        moveInput * moveSpeed + finalWind,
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

        jumpLaunched = true;
        hasLeftGround = false;
        isGrounded = false;

        jumpRequested = false;
        jumpBufferCounter = 0f;
        chargeTime = 0f;

        airTime = 0f;
    }
    WindManager GetActiveWindManager()
    {
        foreach (WindManager manager in windManagers)
        {
            if (manager != null &&
                manager.IsInsideBoundary(playerCollider))
            {
                return manager;
            }
        }

        return null;
    }

        void ApplyAirWind()
    {
        airTime += Time.fixedDeltaTime;

        WindManager activeWindManager = GetActiveWindManager();

        if (activeWindManager == null)
            return;

        float windForce = activeWindManager.GetWindForce(playerCollider);

        if (windForce == 0f)
            return;

        float currentMultiplier = Mathf.Min(
            airWindMultiplier + airTime * airWindGrowth,
            maxAirWindMultiplier
        );

        float finalWind = Mathf.Abs(windForce) * currentMultiplier;

        Vector2 windDirection = activeWindManager.GetWindDirectionVector();

        rb.AddForce(
            windDirection * finalWind,
            ForceMode2D.Force
        );
    }
    public void SetUnderwater(bool isUnderwater)
    {
        if (isUnderwater)
        {
            rb.gravityScale = underwaterGravityScale;
            maxJumpPower = underwaterMaxJumpPower;
        }
        else
        {
            rb.gravityScale = normalGravityScale;
            maxJumpPower = normalMaxJumpPower;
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
