using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject _optionsPanel;
    [SerializeField] private GameObject _creditsPanel;
    [Header("Editable Start Panel")]
    [SerializeField] private GameObject _startPanel;
    [SerializeField] private GameObject _startPanelTitle;
    [SerializeField] private GameObject _startPanelConfirmTitle;
    [SerializeField] private GameObject _startPanelWarning;
    [SerializeField] private Button _startContinueButton;
    [SerializeField] private Button _startNewGameButton;
    [SerializeField] private Button _startBackButton;

    [Header("Start Panel Popup")]
    [SerializeField] private RectTransform _startPanelWindow;
    [SerializeField, Min(.01f)] private float _startPopupDuration = .3f;
    [SerializeField, Range(.1f,1f)] private float _startPopupScale = .65f;
    [SerializeField, Range(0f,.2f)] private float _startPopupOvershoot = .04f;

    [Header("Fallback Panel Skin (only without scene panel)")]
    [SerializeField] private Sprite _startPanelSprite;
    [SerializeField] private Sprite _startButtonSprite;
    private Canvas _choice;
    private bool _starting;
    private bool _confirming;
    private CanvasGroup _startPanelGroup;
    private float _startPanelAlpha = 1f;
    private Coroutine _startPanelFade;
    private Vector3 _startWindowBaseScale = Vector3.one;

    private bool HasEditablePanel => _startPanel != null &&
        _startContinueButton != null && _startNewGameButton != null && _startBackButton != null;

    private void Awake()
    {
        if (_startPanel == null) return;
        _startPanelGroup = _startPanel.GetComponent<CanvasGroup>();
        if (_startPanelGroup == null) _startPanelGroup = _startPanel.AddComponent<CanvasGroup>();
        _startPanelAlpha = _startPanelGroup.alpha;
        if (_startPanelWindow == null)
            _startPanelWindow = _startPanel.transform.Find("StartPanel") as RectTransform;
        if (_startPanelWindow != null)
            _startWindowBaseScale = _startPanelWindow.localScale;
        _startPanel.SetActive(false);
        if (!HasEditablePanel) return;
        _startContinueButton.onClick.AddListener(ContinueSavedJourney);
        _startNewGameButton.onClick.AddListener(ChooseNewJourney);
        _startBackButton.onClick.AddListener(BackFromChoice);
    }

    private void ContinueSavedJourney()
    {
        if (!_starting) StartCoroutine(Launch(true));
    }

    private void ChooseNewJourney()
    {
        if (_starting) return;
        if (_confirming) StartCoroutine(Launch(false));
        else ShowChoice(true);
    }

    private void BackFromChoice()
    {
        if (_starting) return;
        if (_confirming) ShowChoice(false);
        else if (HasEditablePanel && _startPanel.activeSelf)
        {
            if (_startPanelFade == null)
                _startPanelFade = StartCoroutine(AnimateEditablePanel(false));
        }
        else CloseChoice();
    }

    private void ShowEditableChoice(bool confirm)
    {
        bool wasOpen = _startPanel.activeSelf;
        _confirming = confirm;
        if (_startPanelTitle != null) _startPanelTitle.SetActive(!confirm);
        if (_startPanelConfirmTitle != null) _startPanelConfirmTitle.SetActive(confirm);
        if (_startPanelWarning != null) _startPanelWarning.SetActive(confirm);
        _startContinueButton.gameObject.SetActive(!confirm);
        _startPanel.transform.SetAsLastSibling();
        _startPanel.SetActive(true);

        if (!wasOpen && _startPanelGroup != null)
        {
            if (_startPanelFade != null) StopCoroutine(_startPanelFade);
            _startPanelFade = StartCoroutine(AnimateEditablePanel(true));
        }
    }

    private IEnumerator AnimateEditablePanel(bool opening)
    {
        _startPanelGroup.interactable = false;
        _startPanelGroup.blocksRaycasts = true;
        if (opening)
        {
            _startPanelGroup.alpha = 0f;
            if (_startPanelWindow != null)
                _startPanelWindow.localScale = _startWindowBaseScale * _startPopupScale;
        }
        float fromAlpha = _startPanelGroup.alpha;
        float toAlpha = opening ? _startPanelAlpha : 0f;
        Vector3 fromScale = _startPanelWindow != null ? _startPanelWindow.localScale : _startWindowBaseScale;
        Vector3 toScale = _startWindowBaseScale * (opening ? 1f : _startPopupScale);
        float duration = Mathf.Max(.01f,_startPopupDuration);
        float elapsed = 0f;
        while (elapsed < duration && _startPanel.activeSelf)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed/duration);
            float smooth = 1f-Mathf.Pow(1f-t,3f);
            _startPanelGroup.alpha = Mathf.Lerp(fromAlpha,toAlpha,smooth);
            if (_startPanelWindow != null)
            {
                Vector3 scale = Vector3.Lerp(fromScale,toScale,smooth);
                if (opening) scale += _startWindowBaseScale*(Mathf.Sin(t*Mathf.PI)*_startPopupOvershoot);
                _startPanelWindow.localScale = scale;
            }
            yield return null;
        }
        if (!opening)
        {
            _startPanel.SetActive(false);
            _confirming = false;
        }
        if (_startPanelWindow != null) _startPanelWindow.localScale = _startWindowBaseScale;
        _startPanelGroup.alpha = _startPanelAlpha;
        _startPanelGroup.interactable = true;
        _startPanelFade = null;
    }

    public void StartGame()
    {
        if (_starting || _choice != null || (HasEditablePanel && _startPanel.activeSelf)) return;
        if (CheckpointSaveManager.Instance != null && CheckpointSaveManager.Instance.HasSave)
            ShowChoice(false);
        else
            StartCoroutine(Launch(false));
    }

    private void ShowChoice(bool confirm)
    {
        if (HasEditablePanel)
        {
            ShowEditableChoice(confirm);
            return;
        }
        if (_choice != null) Destroy(_choice.gameObject);
        _choice=LWBFUI.Canvas("StartPanelCanvas",200);
        RectTransform panel=LWBFUI.Panel(_choice,new Vector2(650,440));
        panel.parent.name="StartPanel";
        panel.name="PanelArtwork";
        if (_startPanelSprite!=null)
        {
            Image frame=panel.parent.GetComponent<Image>();
            if(frame!=null)frame.color=Color.clear;
            Image artwork=panel.GetComponent<Image>();
            Skin(artwork,_startPanelSprite);
            panel.sizeDelta=new Vector2(650,440);
        }
        LWBFUI.Text("Title",panel,new Vector2(.5f,.5f),new Vector2(0,155),new Vector2(590,65),
            confirm?"Start a new journey?":"Continue your journey?",38,LWBFUI.Gold);
        if (confirm)
        {
            LWBFUI.Text("Warning",panel,new Vector2(.5f,.5f),new Vector2(0,70),new Vector2(550,90),
                "Your previous checkpoint will be erased.",26,LWBFUI.Gold);
            StartChoiceButton(panel,new Vector2(0,-35),new Vector2(420,68),"Start New Game",()=>StartCoroutine(Launch(false)));
            StartChoiceButton(panel,new Vector2(0,-125),new Vector2(420,68),"Back",()=>ShowChoice(false));
        }
        else
        {
            StartChoiceButton(panel,new Vector2(0,55),new Vector2(420,68),"Continue",()=>StartCoroutine(Launch(true)));
            StartChoiceButton(panel,new Vector2(0,-35),new Vector2(420,68),"Start New Game",()=>ShowChoice(true));
            StartChoiceButton(panel,new Vector2(0,-125),new Vector2(420,68),"Back",CloseChoice);
        }
        StartCoroutine(OpenAnimation((RectTransform)panel.parent));
    }

    private void StartChoiceButton(Transform parent,Vector2 position,Vector2 size,string label,System.Action action)
    {
        Button button=LWBFUI.Button(parent,position,size,label,action);
        if(_startButtonSprite==null)return;
        Image frame=button.GetComponent<Image>();
        if(frame!=null)frame.color=Color.clear;
        Image artwork=button.targetGraphic as Image;
        if(artwork!=null)
        {
            Skin(artwork,_startButtonSprite);
            artwork.rectTransform.sizeDelta=size;
            artwork.raycastTarget=true;
        }
    }

    private static void Skin(Image image,Sprite sprite)
    {
        if(image==null || sprite==null)return;
        image.sprite=sprite;
        image.color=Color.white;
        image.type=sprite.border.sqrMagnitude>0f?Image.Type.Sliced:Image.Type.Simple;
        image.preserveAspect=false;
    }

    private IEnumerator OpenAnimation(RectTransform panel)
    {
        float elapsed=0f;
        while (panel!=null && elapsed<.3f)
        {
            elapsed+=Time.unscaledDeltaTime;
            panel.localScale=Vector3.one*Mathf.Lerp(.65f,1f,Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/.3f)));
            yield return null;
        }
    }

    private void CloseChoice()
    {
        if (_startPanelFade != null)
        {
            StopCoroutine(_startPanelFade);
            _startPanelFade = null;
        }
        if (_startPanelGroup != null)
        {
            _startPanelGroup.alpha = _startPanelAlpha;
            _startPanelGroup.interactable = true;
        }
        if (_startPanelWindow != null) _startPanelWindow.localScale = _startWindowBaseScale;
        if (_startPanel != null) _startPanel.SetActive(false);
        _confirming = false;
        if (_choice != null) Destroy(_choice.gameObject);
        _choice=null;
    }

    private IEnumerator Launch(bool resume)
    {
        if(_starting) yield break;
        _starting=true;
        CloseChoice();
        Canvas canvas=LWBFUI.Canvas("Journey transition",300);
        Image fade=LWBFUI.Image("Fade",canvas.transform,new Vector2(.5f,.5f),Vector2.zero,Vector2.zero,Color.clear);
        LWBFUI.Stretch(fade.rectTransform); fade.raycastTarget=true;
        yield return LWBFUI.Fade(fade,0,1,.65f);
        if (CheckpointSaveManager.Instance != null)
        {
            if(resume) CheckpointSaveManager.Instance.LoadSavedScene();
            else CheckpointSaveManager.Instance.NewGame();
        }
        else SceneManager.LoadScene("PhoebeHouseInterior");
    }

    public void OpenOptions()
    {
        if(_optionsPanel!=null) _optionsPanel.SetActive(true);
        if(_creditsPanel!=null) _creditsPanel.SetActive(false);
    }

    public void OpenCredits()
    {
        if(_creditsPanel!=null) _creditsPanel.SetActive(true);
        if(_optionsPanel!=null) _optionsPanel.SetActive(false);
    }

    public void ClosePanels()
    {
        if(_optionsPanel!=null) _optionsPanel.SetActive(false);
        if(_creditsPanel!=null) _creditsPanel.SetActive(false);
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
