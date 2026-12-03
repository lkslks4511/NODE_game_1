using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleMenu : MonoBehaviour
{
    [Header("게임 씬 이름 (Build Profiles에 등록된 이름)")]
    [SerializeField] private string gameSceneName = "TestScene";

    [Header("버튼")]
    [SerializeField] private Button continueButton;

    private void Start()
    {
        // 저장 데이터가 없으면 이어하기 버튼을 누를 수 없게 한다.
        if (continueButton != null)
            continueButton.interactable = HasSaveData();
    }

    private bool HasSaveData()
    {
        // TODO: SaveManager를 만든 뒤 실제 저장 파일 확인으로 교체
        return false;
    }

    public void OnClickContinue()
    {
        // TODO: SaveManager와 연결해서 저장된 위치에서 시작하게 하기
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnClickNewGame()
    {
        // TODO: 저장 데이터가 있으면 "기존 진행이 삭제됩니다" 확인 팝업 띄우기
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnClickSettings()
    {
        // TODO: 설정 화면 만든 뒤 열기
        Debug.Log("설정 화면은 아직 준비 중");
    }

    public void OnClickQuit()
    {
#if UNITY_EDITOR
        // 에디터에서는 플레이 모드만 종료
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
