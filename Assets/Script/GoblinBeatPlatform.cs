using UnityEngine;

// Attach to a rectangular ledge with a SpriteRenderer and BoxCollider2D.
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class GoblinBeatPlatform : MonoBehaviour
{
    public enum BeatGroup { A, B }
    [SerializeField] private BeatGroup group = BeatGroup.A;
    private const double Phase = 3.0;
    private SpriteRenderer body;
    private BoxCollider2D box;
    private SpriteRenderer[] edges;
    private Color original;
    private bool originalVisible, originalSolid;
    private static Sprite pixel;
    private static Texture2D texture;

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        original = body.color;
        originalVisible = body.enabled;
        originalSolid = box.enabled;
        if (!pixel)
        {
            texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            pixel = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(.5f, .5f), 1);
        }
        edges = new SpriteRenderer[4];
        Vector2 size = box.size;
        // Keep outline thickness even on blocks whose transform is stretched.
        Vector3 scale = transform.lossyScale;
        float sx = Mathf.Max(.0001f, Mathf.Abs(scale.x));
        float sy = Mathf.Max(.0001f, Mathf.Abs(scale.y));
        float stroke = Mathf.Min(size.x * sx, size.y * sy) * .14f;
        for (int i = 0; i < 4; ++i)
        {
            bool horizontal = i < 2;
            float sign = (i % 2 == 0) ? -1f : 1f;
            var edge = new GameObject("Beat outline " + i);
            edge.layer = gameObject.layer;
            edge.transform.SetParent(transform, false);
            Vector2 shift = horizontal
                ? new Vector2(0, sign * (size.y - stroke/sy) * .5f)
                : new Vector2(sign * (size.x - stroke/sx) * .5f, 0);
            edge.transform.localPosition = box.offset + shift;
            edge.transform.localScale = horizontal
                ? new Vector3(size.x, stroke/sy, 1)
                : new Vector3(stroke/sx, size.y, 1);
            var renderer = edge.AddComponent<SpriteRenderer>();
            renderer.sprite = pixel;
            renderer.sortingLayerID = body.sortingLayerID;
            renderer.sortingOrder = body.sortingOrder;
            edges[i] = renderer;
        }
    }

    private void OnEnable() => ApplyPhase();
    private void FixedUpdate() => ApplyPhase();

    private void ApplyPhase()
    {
        // Shared physics time: enabling a platform late does not restart its cycle.
        double t = Time.fixedTimeAsDouble % (2 * Phase);
        bool solid = (t >= Phase) == (group == BeatGroup.A);
        double local = t % Phase;
        bool warning = local >= Phase - 1;
        float beat = warning ? Mathf.Pow(Mathf.Sin((float)(local - (Phase - 1)) * 3f * Mathf.PI), 2f) : 0f;
        box.enabled = solid;
        body.enabled = solid;
        Color tint = original;
        tint.a *= 1f - .65f * beat;
        body.color = tint;
        foreach (var edge in edges)
        {
            edge.enabled = !solid && warning;
            if (edge.enabled) edge.color = new Color(.45f, 1f, .93f, .2f + .65f * beat);
        }
    }

    private void OnDisable()
    {
        if (!body) return;
        body.enabled = originalVisible;
        body.color = original;
        box.enabled = originalSolid;
        foreach (var edge in edges) if (edge) edge.enabled = false;
    }
}
