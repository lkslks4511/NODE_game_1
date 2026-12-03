
using UnityEngine;
using UnityEngine.InputSystem;

public class StageTeleportManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Rigidbody2D playerRb;

    [Header("Stage Start Positions")]
    [SerializeField] private Transform[] stageStartPoints = new Transform[5];

    void Awake()
    {
        if (player != null && playerRb == null)
            playerRb = player.GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (Keyboard.current == null)
            return;

        for (int i = 0; i < stageStartPoints.Length; i++)
        {
            Key numberKey = Key.Digit1 + i;
            Key numpadKey = Key.Numpad1 + i;

            if (Keyboard.current[numberKey].wasPressedThisFrame ||
                Keyboard.current[numpadKey].wasPressedThisFrame)
            {
                TeleportToStage(i);
            }
        }
    }

    void TeleportToStage(int stageIndex)
    {
        if (stageIndex >= stageStartPoints.Length ||
            stageStartPoints[stageIndex] == null)
        {
            Debug.LogWarning($"Stage {stageIndex + 1} 시작 위치가 설정되지 않았습니다.");
            return;
        }

        Vector3 targetPosition = stageStartPoints[stageIndex].position;

        if (playerRb != null)
        {
            playerRb.position = targetPosition;
            playerRb.linearVelocity = Vector2.zero;
            playerRb.angularVelocity = 0f;
        }
        else if (player != null)
        {
            player.position = targetPosition;
        }

        Debug.Log($"Stage {stageIndex + 1} 시작 위치로 이동");
    }
}
