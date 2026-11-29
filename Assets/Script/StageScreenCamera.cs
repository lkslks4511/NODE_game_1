using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class StageScreenCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [Tooltip("0이면 화면 수 제한 없음")]
    [SerializeField, Min(0)] private int screenCount = 0;
    [SerializeField, Min(0f)] private float boundaryMargin = 0.05f;
    [SerializeField, Range(0.03f, 0.35f)] private float smoothTime = 0.10f;

    private float firstCenterY;
    private float screenHeight;
    private float velocityY;
    private int screenIndex;

    private void Start()
    {
        Camera cam = GetComponent<Camera>();

        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) target = player.transform;
        }

        if (target == null || !cam.orthographic)
        {
            Debug.LogError(
                "StageScreenCamera: Target에 Player를 넣고 카메라를 Orthographic으로 설정하세요.",
                this);
            enabled = false;
            return;
        }

        // Play 시작 시 카메라 위치가 첫 화면의 중심이다.
        firstCenterY = transform.position.y;
        screenHeight = cam.orthographicSize * 2f;
    }

    private void LateUpdate()
    {
        if (target == null) return;

        float firstBottom = firstCenterY - screenHeight * 0.5f;
        float playerHeight = target.position.y - firstBottom;
        float margin = Mathf.Clamp(boundaryMargin, 0f, screenHeight * 0.1f);

        // 이동 중인 카메라가 아니라 고정된 맵 경계를 기준으로 판단한다.
        if (playerHeight > (screenIndex + 1) * screenHeight + margin)
            screenIndex = Mathf.FloorToInt((playerHeight - margin) / screenHeight);
        else if (playerHeight < screenIndex * screenHeight - margin)
            screenIndex = Mathf.FloorToInt((playerHeight + margin) / screenHeight);

        screenIndex = Mathf.Max(0, screenIndex);
        if (screenCount > 0)
            screenIndex = Mathf.Min(screenIndex, screenCount - 1);

        Vector3 position = transform.position;
        float goalY = firstCenterY + screenIndex * screenHeight;
        position.y = Mathf.SmoothDamp(position.y, goalY, ref velocityY, smoothTime);
        transform.position = position;
    }
}