
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(100)]
public class PlayerWallBounce : MonoBehaviour
{
    [Header("Wall Bounce")]
    [SerializeField] private float bounceMultiplier = 0.7f;
    [SerializeField] private float minImpactSpeed = 0.5f;
    [SerializeField] private float maxBounceSpeed = 15f;

    // 작을수록 더 완만한 경사도 벽으로 취급
    [SerializeField, Range(0f, 1f)]
    private float minWallNormalX = 0.65f;

    // 연속 반동 방지
    [SerializeField] private float bounceCooldown = 0.08f;

    [Header("Ground Detection")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private LayerMask groundLayer;

    [SerializeField] private float groundRayDistance = 0.25f;
    [SerializeField] private float minGroundNormalY = 0.75f;

    private Rigidbody2D rb;

    // 물리 충돌 직전에 사용하던 속도
    private Vector2 velocityBeforeCollision;

    private float lastBounceTime = -100f;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    void FixedUpdate()
    {
        // PlayerMovement의 물리 처리 이후 속도를 기록
        velocityBeforeCollision = rb.linearVelocity;
    }

    // 최초 충돌
    void OnCollisionEnter2D(Collision2D collision)
    {
        TryWallBounce(collision);
    }

    // 이미 벽에 접촉한 상태에서 점프하는 상황도 검사
    void OnCollisionStay2D(Collision2D collision)
    {
        TryWallBounce(collision);
    }

    void TryWallBounce(Collision2D collision)
    {
        // 반동 쿨타임 검사
        if (Time.fixedTime - lastBounceTime < bounceCooldown)
            return;

        // 특수 오브젝트는 기본 반동에서 제외
        if (collision.collider.GetComponentInParent<NoWallBounce2D>() != null)
            return;

        // 바닥에 서 있는 상태에서는 벽 반동 금지
        if (IsStandingOnGround())
            return;

        // 충돌 전 수평 속도
        float horizontalSpeed =
            Mathf.Abs(velocityBeforeCollision.x);

        if (horizontalSpeed < minImpactSpeed)
            return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D contact = collision.GetContact(i);
            Vector2 normal = contact.normal;

            // 평평하거나 지나치게 완만한 지형 제외
            if (Mathf.Abs(normal.x) < minWallNormalX)
                continue;

            // 천장 방향 표면 제외
            if (normal.y < -0.05f || normal.y > PlayerMovement.WallNormalY)
                continue;

            // 실제로 벽을 향해 이동하고 있는지 검사
            float approachSpeed =
                -Vector2.Dot(
                    velocityBeforeCollision,
                    normal
                );

            if (approachSpeed <= 0f)
                continue;

            // 벽으로 향하는 수평 속도인지 확인
            if (velocityBeforeCollision.x * normal.x >= 0f)
                continue;

            // 접근 속도에 비례한 반발 속력
            float bounceSpeed = Mathf.Clamp(
                approachSpeed * bounceMultiplier,
                0f,
                maxBounceSpeed
            );

            // 벽의 반대쪽 방향
            float bounceDirection = Mathf.Sign(normal.x);

            // Y 속도 유지, X 속도만 반발
            rb.linearVelocity = new Vector2(
                bounceDirection * bounceSpeed,
                velocityBeforeCollision.y
            );

            lastBounceTime = Time.fixedTime;

            Debug.Log(
                $"Wall Bounce | Impact: {approachSpeed:F2}" +
                $" | Bounce: {bounceSpeed:F2}" +
                $" | Y: {velocityBeforeCollision.y:F2}"
            );

            break;
        }
    }

    // 발밑에 실제로 서 있을 수 있는 지면이 있는지 검사
    bool IsStandingOnGround()
    {
        if (groundCheck == null)
            return false;

        RaycastHit2D hit = Physics2D.Raycast(
            groundCheck.position + Vector3.up * 0.1f,
            Vector2.down,
            groundRayDistance,
            groundLayer
        );

        if (hit.collider == null)
            return false;

        // 벽을 바닥으로 잘못 판단하지 않도록 법선 검사
        if (hit.normal.y < minGroundNormalY)
            return false;

        return rb.linearVelocity.y <= 0.05f;
    }
}

