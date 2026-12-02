using UnityEngine;

public class WindVisualEffect : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WindManager windManager;
    [SerializeField] private BoxCollider2D boundary;
    [SerializeField] private ParticleSystem particles;

    [Header("Particle Settings")]
    [SerializeField] private float emissionInterval = 0.08f;
    [SerializeField] private float particleSpeed = 2f;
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

        // 바람이 멈추면 새로운 파티클 생성 중단
        if (Mathf.Approximately(windManager.CurrentWindForce, 0f))
        {
            timer = 0f;
            return;
        }

        timer += Time.deltaTime;

        while (timer >= emissionInterval)
        {
            timer -= emissionInterval;
            EmitParticle();
        }
    }

    void EmitParticle()
    {
        // 바람 방향 가져오기
        Vector2 direction = windManager.GetWindDirectionVector();

        // Boundary 내부의 랜덤 위치 계산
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