using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

public class PauseMenu : MonoBehaviour
{
    // 다른 스크립트(플레이어 등)에서 일시정지 중인지 확인할 때 사용
    // 예: if (PauseMenu.IsPaused) return;
    public static bool IsPaused { get; private set; }

    [Header("켜고 끌 일시정지 패널")]
    [SerializeField] private GameObject pausePanel;

    [Header("타이틀 씬 이름")]
    [SerializeField] private string titleSceneName = "MainMenu";

    private void Awake()
    {
        EnsureEventSystem();

        if (pausePanel != null)
            pausePanel.SetActive(false);

        ResetPauseState();
    }

    private void Update()
    {
        if (EscapePressed())
        {
            if (IsPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        if (pausePanel != null)
            pausePanel.SetActive(true);

        Time.timeScale = 0f;   // 게임 시간 정지
        IsPaused = true;
    }

    public void Resume()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        ResetPauseState();
    }

    public void OnClickSettings()
    {
        // TODO: 설정 화면 만든 뒤 열기
        Debug.Log("설정 화면은 아직 준비 중");
    }

    public void OnClickSaveAndTitle()
    {
        // TODO: SaveManager를 만든 뒤 여기서 저장하기
        ResetPauseState();
        SceneManager.LoadScene(titleSceneName);
    }

    public void OnClickQuit()
    {
        // TODO: 종료 전에 저장하기
        ResetPauseState();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void ResetPauseState()
    {
        Time.timeScale = 1f;
        IsPaused = false;
    }

    private void OnDestroy()
    {
        // 씬이 바뀌어 메뉴가 사라질 때 게임이 멈춘 채로 남지 않게 한다.
        ResetPauseState();
    }

    private bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    // 씬에 EventSystem이 없으면 버튼이 클릭되지 않으므로 자동으로 만들어 준다.
    private void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null) return;

        var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        eventSystem.AddComponent<InputSystemUIInputModule>();
#else
        eventSystem.AddComponent<StandaloneInputModule>();
#endif
    }
}
