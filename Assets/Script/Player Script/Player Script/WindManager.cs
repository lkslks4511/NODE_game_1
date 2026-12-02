
using UnityEngine;

public class WindManager : MonoBehaviour
{
    public enum WindMode
    {
        Alternating,    // 좌우 반복
        OneDirection    // 한 방향 유지
    }

    public enum WindDirectionMode
    {
        Left,
        Right
    }
    [Header("Wind Angle")]
    [SerializeField] private float windAngle = 0f;
    public float WindAngle => windAngle;
    public WindMode WindModeType => windMode;

    [Header("Wind Mode")]
    [SerializeField] private WindMode windMode = WindMode.Alternating;

    [SerializeField] private WindDirectionMode oneDirection =
        WindDirectionMode.Left;

    [Header("Wind Settings")]
    [SerializeField] private float windStrength = 20f;

    [Header("Wind Duration")]
    [SerializeField] private float windDuration = 5f;
    [SerializeField] private float calmDuration = 2f;

    [Header("Boundary")]
    [SerializeField] private WindBoundary windBoundary;

    private float timer;

    private enum WindState
    {
        Left,
        CalmAfterLeft,
        Right,
        CalmAfterRight
    }

    private WindState currentState = WindState.Left;

    public float WindDirection { get; private set; }
    public float CurrentWindForce { get; private set; }

    public Vector2 GetWindDirectionVector()
    {
        float directionX = WindDirection;

        float angleRad = windAngle * Mathf.Deg2Rad;

        return new Vector2(
            directionX * Mathf.Cos(angleRad),
            Mathf.Sin(angleRad)
        ).normalized;
    }
    void Awake()
{
    if (windBoundary == null)
    {
        Debug.LogError("Wind Boundary가 설정되지 않았습니다.");
        return;
    }

    // 기준 Boundary의 Collider 설정
    BoxCollider2D ownCollider =
        windBoundary.GetComponent<BoxCollider2D>();

    if (ownCollider != null)
    {
        ownCollider.isTrigger = true;
    }
    else
    {
        Debug.LogError("Wind Boundary에 BoxCollider2D가 없습니다.");
    }

    // 배열이 존재할 때만 다른 Boundary 설정
    if (windBoundary.windBoundaries != null)
    {
        foreach (BoxCollider2D boundary in windBoundary.windBoundaries)
        {
            if (boundary != null)
                boundary.isTrigger = true;
        }
    }

    // 바람 초기 상태 설정
    if (windMode == WindMode.OneDirection)
    {
        WindDirection = oneDirection == WindDirectionMode.Left ? -1f : 1f;
        CurrentWindForce = WindDirection * windStrength;
    }
    else
    {
        UpdateWind();
    }
}

    void Update()
    {
        // 단방향 모드
        if (windMode == WindMode.OneDirection)
        {
            WindDirection = oneDirection ==
                WindDirectionMode.Left ? -1f : 1f;

            CurrentWindForce = WindDirection * windStrength;
            return;
        }

        // 양방향 모드
        timer += Time.deltaTime;

        switch (currentState)
        {
            case WindState.Left:
                if (timer >= windDuration)
                    ChangeState(WindState.CalmAfterLeft);
                break;

            case WindState.CalmAfterLeft:
                if (timer >= calmDuration)
                    ChangeState(WindState.Right);
                break;

            case WindState.Right:
                if (timer >= windDuration)
                    ChangeState(WindState.CalmAfterRight);
                break;

            case WindState.CalmAfterRight:
                if (timer >= calmDuration)
                    ChangeState(WindState.Left);
                break;
        }

        UpdateWind();
    }

    void ChangeState(WindState newState)
    {
        currentState = newState;
        timer = 0f;
    }

    void UpdateWind()
    {
        switch (currentState)
        {
            case WindState.Left:
                WindDirection = -1f;
                break;

            case WindState.Right:
                WindDirection = 1f;
                break;

            default:
                WindDirection = 0f;
                break;
        }

        CurrentWindForce = WindDirection * windStrength;
    }

    public bool IsInsideBoundary(Collider2D playerCollider)
    {
        if (windBoundary == null)
            return false;

        return windBoundary.IsInside(playerCollider);
    }
    public float GetWindForce(Collider2D playerCollider)
    {
        if (IsInsideBoundary(playerCollider))
            return CurrentWindForce;

        return 0f;
    }
}
