
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 4.5f;

    [Tooltip("Maximum downward speed during free fall, in world units per second.")]
    [SerializeField, Min(0.1f)] private float fallSpeed = 10f;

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

    private readonly System.Collections.Generic.List<ContactPoint2D> contacts =
        new System.Collections.Generic.List<ContactPoint2D>(8);
    // Ignore tiny normal deviations on flat seams (about two degrees).
    private const float FlatNormalY = 0.999391f;
    private IcePlatform supportIce;
    private bool coasting;
    private float iceSpeed;
    private float previousStepX;
    internal const float WallNormalY = 0.087156f;
    private float slideSpeed;
    private Vector2 lastDownhill;
    private bool sliding;

    private Rigidbody2D rb;
    [Header("Wind Settings")]
    [SerializeField] private WindManager[] windManagers;
    [SerializeField] private float groundWindMultiplier = 0.05f;
    [SerializeField] private float airWindMultiplier = 5f;
    [SerializeField] private float airWindGrowth = 2f;
    [SerializeField] private float maxAirWindMultiplier = 15f;

    private Collider2D playerCollider;
    private float airTime;

    private WindManager GetActiveWind()
    {
        if (windManagers == null || playerCollider == null)
            return null;

        foreach (WindManager wind in windManagers)
        {
            if (wind != null && wind.isActiveAndEnabled &&
                wind.IsInsideBoundary(playerCollider))
            {
                return wind;
            }
        }

        return null;
    }

    private void ApplyAirWind()
    {
        airTime += Time.fixedDeltaTime;

        WindManager wind = GetActiveWind();
        if (wind == null || wind.CurrentWindForce == 0f)
            return;

        float multiplier = Mathf.Min(
            airWindMultiplier + airTime * airWindGrowth,
            maxAirWindMultiplier
        );

        Vector2 force = wind.GetWindDirectionVector()
                        * Mathf.Abs(wind.CurrentWindForce)
                        * multiplier;

        rb.AddForce(force, ForceMode2D.Force);
    }
    [SerializeField, Range(0.05f, 1f)]
    private float underwaterGravityMultiplier = 0.5f;

    private int waterContactCount;
    private float gravityBeforeWater;

    public void SetUnderwater(bool underwater)
    {
        if (underwater)
        {
            waterContactCount++;

            if (waterContactCount == 1)
            {
                gravityBeforeWater = rb.gravityScale;
                rb.gravityScale = gravityBeforeWater * underwaterGravityMultiplier;
            }

            return;
        }

        if (waterContactCount == 0)
            return;

        waterContactCount--;

        if (waterContactCount == 0)
            rb.gravityScale = gravityBeforeWater;
    }

    private SpriteRenderer sprite;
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
    [SerializeField, Min(0f)] private float iceJumpBufferTime = 0.16f;
    [SerializeField, Min(0f)] private float iceEdgeGraceTime = 0.10f;
    private double icePressUntil = double.NegativeInfinity;
    private double iceEdgeUntil = double.NegativeInfinity;
    private float bufferedDirection;
    [SerializeField, Min(0f)] private float iceJumpMaxSpeed = 0.12f;
    private float jumpBufferCounter;
    private bool isGrounded;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        sprite = GetComponent<SpriteRenderer>();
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

        if (sliding)
        {

            return;
        }
        if (jumpRequested)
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
            double now = Time.timeAsDouble;
            bool fastOnIce = isGrounded && (supportIce || now <= iceEdgeUntil)
                && IceJumpSpeed() > 2f * iceJumpMaxSpeed;
            icePressUntil = fastOnIce ? double.NegativeInfinity : now + iceJumpBufferTime;
            bufferedDirection = moveInput;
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

    float IceJumpSpeed()
    {
        float carry = supportIce ? (coasting ? iceSpeed : previousStepX) : rb.linearVelocity.x;
        return Mathf.Max(Mathf.Abs(carry), Mathf.Abs(rb.linearVelocity.x));
    }

    void HandleGrounded()
    {
        if (supportIce || iceEdgeUntil > double.NegativeInfinity)
        {
            // Ice uses its own one-shot buffer; never fall through to the ground buffer.
            if (Time.timeAsDouble > icePressUntil || jumpRequested)
                return;
            if (IceJumpSpeed() > iceJumpMaxSpeed)
                return;
            StartCharging();
            if (!Keyboard.current.spaceKey.isPressed)
            {
                jumpDirection = bufferedDirection;
                RequestJump();
            }
            return;
        }
        if (jumpBufferCounter > 0f &&
            Keyboard.current.spaceKey.isPressed &&
            !jumpRequested)
        {
            StartCharging();
        }
    }

    void StartCharging()
    {
        icePressUntil = double.NegativeInfinity;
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
        bool grounded = ReadSupport(out Vector2 slopeNormal);
        if (grounded) airTime = 0f;
        if (!grounded && slopeNormal != Vector2.zero)
        {
            coasting = false;
            icePressUntil = iceEdgeUntil = double.NegativeInfinity;
            SlideDown(slopeNormal);
            previousStepX = rb.linearVelocity.x;
            return;
        }
        sliding = false;
        if (grounded)
            iceEdgeUntil = supportIce ? Time.fixedTimeAsDouble + iceEdgeGraceTime : double.NegativeInfinity;

        bool iceGrace = !grounded && isGrounded && Time.fixedTimeAsDouble <= iceEdgeUntil;
        UpdateGroundState(grounded || iceGrace);
        if (!grounded || currentState == PlayerState.Airborne)
            coasting = false;

        if ((supportIce || iceGrace) && isGrounded)
        {
            float speed = IceJumpSpeed();
            if (speed > 2f * iceJumpMaxSpeed)
                icePressUntil = double.NegativeInfinity;
            if (speed > iceJumpMaxSpeed && currentState == PlayerState.Charging)
            {
                currentState = PlayerState.Grounded;
                jumpRequested = false;
                chargeTime = 0f;
                jumpBufferCounter = 0f;
            }
        }

        if (jumpRequested)
        {
            ExecuteJump();
            coasting = false;
            previousStepX = rb.linearVelocity.x;
            return;
        }

        if (iceGrace)
        {
            // Keep real airborne velocity while accepting a late ice-edge input.
            previousStepX = rb.linearVelocity.x;
            return;
        }
        if (supportIce && isGrounded)
        {
            MoveOnIce();
            previousStepX = rb.linearVelocity.x;
            return;
        }
        coasting = false;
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
                if (!grounded && rb.linearVelocity.y <= 0f)
                {
                    float gravityY = Physics2D.gravity.y * rb.gravityScale;
                    float nextY = rb.linearVelocity.y + gravityY * Time.fixedDeltaTime;
                    if (gravityY < 0f && nextY < -fallSpeed)
                    {
                        Vector2 velocity = rb.linearVelocity;
                        velocity.y = -fallSpeed;
                        rb.linearVelocity = velocity;
                        rb.AddForce(Vector2.up * (-gravityY * rb.mass));
                    }
                }
                break;
        }
        previousStepX = rb.linearVelocity.x;
    }

    void MoveOnIce()
    {
        if (!coasting)
            iceSpeed = previousStepX;
        coasting = true;
        bool charging = currentState == PlayerState.Charging;
        float target = charging ? 0f : moveInput * moveSpeed;
        // Scale the platform settings so existing scenes receive the same tuning.
        // While charging, direction keys aim the impulse; the body keeps coasting.
        float rate = charging || moveInput == 0f ? supportIce.coastDeceleration * 1.25f :
            supportIce.steerAcceleration * 0.75f;
        iceSpeed = Mathf.MoveTowards(iceSpeed, target, rate * Time.fixedDeltaTime);
        foreach (ContactPoint2D contact in contacts)
        {
            if (Mathf.Abs(contact.normal.y) <= WallNormalY && iceSpeed * contact.normal.x < 0f)
                iceSpeed = 0f;
        }
        rb.linearVelocity = new Vector2(iceSpeed, rb.linearVelocity.y);
    }

    bool CheckGround() => ReadSupport(out _);

    bool ReadSupport(out Vector2 slopeNormal)
    {
        slopeNormal = Vector2.zero;
        supportIce = null;
        bool flat = false;
        rb.GetContacts(contacts);
        foreach (ContactPoint2D contact in contacts)
        {
            if ((groundLayer.value & (1 << contact.collider.gameObject.layer)) == 0)
                continue;

            Vector2 normal = contact.normal;
            if (Vector2.Dot(rb.linearVelocity, normal) > 0.1f)
                continue;

            if (normal.y >= FlatNormalY)
            {
                flat = true;
                var ice = contact.collider.GetComponentInParent<IcePlatform>();
                if (ice && ice.isActiveAndEnabled)
                    supportIce = ice;
                continue;
            }

            if (normal.y > WallNormalY && normal.y > slopeNormal.y)
                slopeNormal = normal;
        }
        return flat;
    }

    void SlideDown(Vector2 normal)
    {
        Vector2 downhill = new Vector2(normal.y, -normal.x) * Mathf.Sign(normal.x);
        if (!sliding || Vector2.Dot(lastDownhill, downhill) <= 0f)
            slideSpeed = Mathf.Max(0f, Vector2.Dot(rb.linearVelocity, downhill));

        float acceleration = Vector2.Dot(Physics2D.gravity * rb.gravityScale, downhill);
        slideSpeed = Mathf.Clamp(slideSpeed + acceleration * Time.fixedDeltaTime, 0f, 25f);
        rb.linearVelocity = downhill * slideSpeed;
        lastDownhill = downhill;
        sliding = true;
        isGrounded = jumpRequested = jumpLaunched = false;
        currentState = PlayerState.Airborne;
        moveInput = chargeTime = jumpBufferCounter = 0f;
    }

    void UpdateGroundState(bool groundDetected)
    {

        if (currentState == PlayerState.Airborne)
        {
            if (jumpLaunched)
            {

                if (!groundDetected)
                {
                    hasLeftGround = true;
                }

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

        isGrounded = true;
    }

    void HandleMovement()
{
    WindManager wind = GetActiveWind();
    float windX = wind == null ? 0f : wind.CurrentWindForce * groundWindMultiplier;

    rb.linearVelocity = new Vector2(
        moveInput * moveSpeed + windX,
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
        float carryX = 0f;
        if (supportIce && isGrounded)
            carryX = coasting ? iceSpeed : previousStepX;
        else if (isGrounded && Time.fixedTimeAsDouble <= iceEdgeUntil)
            carryX = rb.linearVelocity.x;
        icePressUntil = iceEdgeUntil = double.NegativeInfinity;
        rb.linearVelocity = new Vector2(carryX, 0f);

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








