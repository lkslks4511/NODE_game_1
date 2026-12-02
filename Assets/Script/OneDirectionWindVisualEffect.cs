using UnityEngine;

public class OneDirectionWindVisualEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WindManager windManager;
    [SerializeField] private BoxCollider2D boundary;
    [SerializeField] private ParticleSystem particles;

    [Header("Wind Direction")]
    [SerializeField] private float windAngle = 0f;

    [Header("Particle Settings")]
    [SerializeField] private float emissionInterval = 0.08f;
    [SerializeField] private float particleSpeed = 8f;
    [SerializeField] private float minParticleSize = 0.04f;
    [SerializeField] private float maxParticleSize = 0.08f;

    private float timer;

    void Awake()
    {
        if (boundary == null)
            boundary = GetComponent<BoxCollider2D>();

        if (particles != null)
        {
            var main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            particles.Play();
        }
    }

    void Update()
    {
        if (windManager == null ||
            boundary == null ||
            particles == null)
            return;

        // 바람이 쉬지 않고 계속 파티클 생성
        timer += Time.deltaTime;

        while (timer >= emissionInterval)
        {
            timer -= emissionInterval;
            EmitParticle();
        }

    }

    void EmitParticle()
    {
        // 설정한 각도로 파티클 방향 결정
        float angleRad = windAngle * Mathf.Deg2Rad;

        Vector2 direction = new Vector2(
            Mathf.Cos(angleRad),
            Mathf.Sin(angleRad)
        ).normalized;

        // Boundary 내부 랜덤 위치
        Vector2 randomPosition = new Vector2(
            Random.Range(-boundary.size.x / 2f, boundary.size.x / 2f),
            Random.Range(-boundary.size.y / 2f, boundary.size.y / 2f)
        );

        Vector3 worldPosition = boundary.transform.TransformPoint(
            boundary.offset + randomPosition
        );

        // 파티클 생성
        ParticleSystem.EmitParams emitParams =
            new ParticleSystem.EmitParams();

        emitParams.position = worldPosition;
        emitParams.velocity = direction * particleSpeed;
        emitParams.startColor = Color.white;
        emitParams.startSize = Random.Range(
            minParticleSize,
            maxParticleSize
        );

        particles.Emit(emitParams, 1);
    }
}