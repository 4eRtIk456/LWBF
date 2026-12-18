using UnityEngine.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject _pauseRoot;
    [SerializeField] private GameObject _pausePanel;
    [SerializeField] private GameObject _optionsPanel;

    private Canvas _restartCanvas;
    private bool _isPaused;
    private float _previousTimeScale = 1f;

    private void Awake()
    {
        _pauseRoot.SetActive(false);
        _pausePanel.SetActive(true);
        _optionsPanel.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current == null ||
            !Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        if (!_isPaused)
        {
            PauseGame();
        }
        else if (_optionsPanel.activeSelf)
        {
            BackToPause();
        }
        else
        {
            ResumeGame();
        }
    }

    public void PauseGame()
    {
        if (_isPaused)
        {
            return;
        }

        _isPaused = true;

        _previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        _pauseRoot.SetActive(true);
        _pausePanel.SetActive(true);
        _optionsPanel.SetActive(false);
        if (CheckpointSaveManager.Instance!=null && CheckpointSaveManager.Instance.HasSave)
        {
            _restartCanvas=LWBFUI.Canvas("Checkpoint restart",120);
            ButtonRestart();
        }
    }

    private void ButtonRestart()
    {
        RectTransform button=LWBFUI.Button(_restartCanvas.transform,Vector2.zero,new Vector2(400,65),
            "Restart from Checkpoint",()=>{ Time.timeScale=1; _isPaused=false; CheckpointSaveManager.Instance.LoadSavedScene(); }).GetComponent<RectTransform>();
        button.anchorMin=button.anchorMax=new Vector2(.5f,0);
        button.anchoredPosition=new Vector2(0,65);
    }

    private void HideRestart()
    {
        if (_restartCanvas!=null) Destroy(_restartCanvas.gameObject);
        _restartCanvas=null;
    }

    public void ResumeGame()
    {
        if (!_isPaused)
        {
            return;
        }

        HideRestart();
        _pauseRoot.SetActive(false);
        _optionsPanel.SetActive(false);

        Time.timeScale = _previousTimeScale;
        _isPaused = false;
    }

    public void OpenOptions()
    {
        if(_restartCanvas!=null)_restartCanvas.gameObject.SetActive(false);
        _pausePanel.SetActive(false);
        _optionsPanel.SetActive(true);
    }

    public void BackToPause()
    {
        if(_restartCanvas!=null)_restartCanvas.gameObject.SetActive(true);
        _optionsPanel.SetActive(false);
        _pausePanel.SetActive(true);
    }

    public void ExitGame()
    {
        Time.timeScale = 1f;
        _isPaused = false;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void OnDisable()
    {
        HideRestart();
        if (_isPaused)
        {
            Time.timeScale = _previousTimeScale;
            _isPaused = false;
        }
    }

    public void ExitToMenu()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene("Menu");
    }

}
