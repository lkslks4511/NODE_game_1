using UnityEngine;

// Put outside Assets/Editor, then attach to the existing Main Camera.
// The camera's position when Play starts is the centre of screen 1.
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class StageScreenCamera : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(1)] private int screenCount = 3;
    [Tooltip("World-space margin beyond a boundary before changing screens. Prevents flicker.")]
    [SerializeField, Min(0f)] private float boundaryMargin = 0.05f;

    [SerializeField, Range(0f, 0.9f)] private float peekFraction = 0.5f;
    [SerializeField, Min(0.01f)] private float peekSeconds = 0.22f;
    private float peek;
    private static bool PeekHeld()
    {
#if ENABLE_INPUT_SYSTEM
        var keys = UnityEngine.InputSystem.Keyboard.current;
        return keys != null && keys.wKey.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKey(KeyCode.W);
#else
        return false;
#endif
    }

    private Vector3 firstScreenCentre;
    private float screenHeight;
    private int currentScreen;
    private bool initialized;

    private void Start()
    {
        Camera view = GetComponent<Camera>();
        if (!view.orthographic || target == null)
        {
            Debug.LogError("StageScreenCamera: Assign Player to Target and use an Orthographic camera.", this);
            enabled = false;
            return;
        }
        firstScreenCentre = transform.position;
        screenHeight = view.orthographicSize * 2f;
        currentScreen = 0;
        initialized = true;
        UpdateScreen();
    }

    private void LateUpdate()
    {
        if (initialized && target != null) UpdateScreen();
    }

    private void UpdateScreen()
    {
        int count = Mathf.Max(1, screenCount);
        currentScreen = Mathf.Clamp(currentScreen, 0, count - 1);
        float bottom = firstScreenCentre.y - screenHeight * 0.5f;
        float margin = Mathf.Clamp(boundaryMargin, 0f, screenHeight * 0.1f);
        // Multiple-screen jumps and falls are handled in the same frame.
        while (currentScreen < count - 1 &&
               target.position.y > bottom + (currentScreen + 1) * screenHeight + margin)
            currentScreen++;
        while (currentScreen > 0 &&
               target.position.y < bottom + currentScreen * screenHeight - margin)
            currentScreen--;
        float maxPeek = screenHeight * Mathf.Clamp01(peekFraction);
        float desired = Application.isFocused && PeekHeld() ? maxPeek : 0f;
        peek = Mathf.MoveTowards(peek, desired, maxPeek * Time.deltaTime / Mathf.Max(0.01f, peekSeconds));
        if (currentScreen == count - 1) peek = 0f;
        transform.position = firstScreenCentre + Vector3.up * (currentScreen * screenHeight + peek);
    }
}
