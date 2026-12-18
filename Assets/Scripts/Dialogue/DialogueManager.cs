using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("Dialogue UI")]
    [SerializeField] private GameObject _dialoguePanel;
    [SerializeField] private TMP_Text _speakerName;
    [SerializeField] private TMP_Text _dialogueText;

    [Header("Buttons")]
    [SerializeField] private Button _continueButton;
    [SerializeField] private GameObject _choicePanel;
    [SerializeField] private Button _yesButton;
    [SerializeField] private Button _noButton;

    [Header("Phoebe Portrait")]
    [SerializeField] private GameObject _phoebePortrait;
    [SerializeField] private PhoebePortraitController _portraitController;

    [Header("Cutscene Portraits")]
    [SerializeField] private GameObject _cutscenePortraits;
    [SerializeField] private Image _cutscenePhoebeImage;
    [SerializeField] private PhoebePortraitController _cutscenePhoebeController;
    [SerializeField] private Image _cutsceneIvyImage;

    [Header("Cutscene Portrait Focus")]
    [SerializeField] private float _focusTransitionDuration = 0.2f;
    [SerializeField] private float _activePortraitScale = 1.04f;
    [SerializeField] private Color _inactivePortraitColor =
        new Color(0.46f, 0.46f, 0.52f, 1f);

    [Header("Player")]
    [SerializeField] private PhoebeMovement _playerMovement;

    [Header("Typewriter")]
    [SerializeField] private float _characterDelay = 0.035f;
    [SerializeField] private float _ellipsisCharacterDelay = 0.65f;

    private Action _onYes;
    private Action _onNo;
    private Coroutine _typingCoroutine;
    private Coroutine _focusCoroutine;
    private InputAction _continueInputAction;

    private bool _wasMovementEnabled;
    private bool _isTyping;
    private bool _cutscenePortraitsActive;
    private bool _textOnlyCutsceneActive;
    private bool _cutsceneLineAcknowledged;
    private int _dialogueStartFrame;
    private int _lastContinueFrame = -1;

    private Vector3 _phoebeBaseScale;
    private Vector3 _ivyBaseScale;

    public bool IsOpen { get; private set; }
    public bool CutsceneLineAcknowledged => _cutsceneLineAcknowledged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Another DialogueManager already exists.", this);
            enabled = false;
            return;
        }

        Instance = this;

        _continueInputAction = new InputAction(
            "DialogueContinue",
            InputActionType.Button,
            "<Keyboard>/space"
        );

        _continueButton.onClick.AddListener(ContinueDialogue);
        _yesButton.onClick.AddListener(ChooseYes);
        _noButton.onClick.AddListener(ChooseNo);

        _dialoguePanel.SetActive(false);

        if (_phoebePortrait != null)
        {
            _phoebePortrait.SetActive(false);
        }

        if (_cutscenePortraits != null)
        {
            _cutscenePortraits.SetActive(false);
        }
    }

    private void OnEnable()
    {
        _continueInputAction?.Enable();
    }

    private void OnDisable()
    {
        _continueInputAction?.Disable();
    }

    private void Update()
    {
        if (!IsOpen || _continueButton == null ||
            !_continueButton.gameObject.activeInHierarchy)
        {
            return;
        }

        bool spacePressed = Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame;

        bool actionPressed = _continueInputAction != null &&
            _continueInputAction.WasPressedThisFrame();

        if (spacePressed || actionPressed)
        {
            ContinueDialogue();
        }
    }

    public bool BeginCutscenePortraits()
    {
        _textOnlyCutsceneActive = false;
        if (_cutscenePortraitsActive)
        {
            return true;
        }

        if (_cutscenePortraits == null ||
            _cutscenePhoebeImage == null ||
            _cutsceneIvyImage == null ||
            _cutscenePhoebeController == null)
        {
            Debug.LogWarning(
                "DialogueManager: Cutscene portrait references are missing.",
                this
            );
            return false;
        }

        _cutscenePortraitsActive = true;
        _cutsceneLineAcknowledged = false;

        if (_phoebePortrait != null)
        {
            _phoebePortrait.SetActive(false);
        }

        _phoebeBaseScale = _cutscenePhoebeImage.rectTransform.localScale;
        _ivyBaseScale = _cutsceneIvyImage.rectTransform.localScale;

        _cutscenePortraits.SetActive(true);

        CanvasGroup group = _cutscenePortraits.GetComponent<CanvasGroup>();

        if (group != null)
        {
            group.alpha = 1f;
            group.blocksRaycasts = false;
        }

        _cutscenePhoebeImage.gameObject.SetActive(true);
        _cutsceneIvyImage.gameObject.SetActive(true);

        _cutscenePhoebeImage.color = Color.white;
        _cutsceneIvyImage.color = _inactivePortraitColor;

        _cutscenePhoebeImage.rectTransform.localScale =
            _phoebeBaseScale * _activePortraitScale;

        _cutsceneIvyImage.rectTransform.localScale = _ivyBaseScale;

        return true;
    }

    public void EndCutscenePortraits()
    {
        StopFocusAnimation();
        _cutscenePortraitsActive = false;
        _cutsceneLineAcknowledged = false;

        if (_cutscenePhoebeImage != null)
        {
            _cutscenePhoebeImage.color = Color.white;
            _cutscenePhoebeImage.rectTransform.localScale = _phoebeBaseScale;
        }

        if (_cutsceneIvyImage != null)
        {
            _cutsceneIvyImage.color = Color.white;
            _cutsceneIvyImage.rectTransform.localScale = _ivyBaseScale;
        }

        if (_cutscenePortraits != null)
        {
            _cutscenePortraits.SetActive(false);
        }
    }

    public void BeginTextOnlyCutscene()
    {
        if (_cutscenePortraitsActive)
            EndCutscenePortraits();

        _textOnlyCutsceneActive = true;
        _cutsceneLineAcknowledged = false;

        if (_phoebePortrait != null)
            _phoebePortrait.SetActive(false);
        if (_cutscenePortraits != null)
            _cutscenePortraits.SetActive(false);
    }

    public void ShowDialogue(string speaker, string message)
    {
        ShowDialogue(speaker, message, PhoebeExpression.Neutral);
    }

    public void ShowDialogue(
        string speaker,
        string message,
        PhoebeExpression expression)
    {
        OpenDialogue();
        StopTyping();

        _dialogueStartFrame = Time.frameCount;
        _cutsceneLineAcknowledged = false;

        _speakerName.text = speaker;
        _dialogueText.text = message ?? "";

        _continueButton.gameObject.SetActive(true);
        _choicePanel.SetActive(false);

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        UpdatePortrait(speaker, expression);

        _dialogueText.maxVisibleCharacters = 0;
        _dialogueText.ForceMeshUpdate();

        _isTyping = true;
        _typingCoroutine = StartCoroutine(TypeDialogue());
    }

    public void ShowIvyDialogue(string speaker, string message)
    {
        ShowDialogue(speaker, message, PhoebeExpression.Neutral);
    }

    public void ShowChoice(
        string speaker,
        string question,
        Action onYes,
        Action onNo = null)
    {
        ShowChoice(
            speaker,
            question,
            onYes,
            onNo,
            PhoebeExpression.Neutral
        );
    }

    public void ShowChoice(
        string speaker,
        string question,
        Action onYes,
        Action onNo,
        PhoebeExpression expression)
    {
        OpenDialogue();
        StopTyping();

        _dialogueStartFrame = Time.frameCount;

        _speakerName.text = speaker;
        _dialogueText.text = question ?? "";
        _dialogueText.maxVisibleCharacters = int.MaxValue;

        _onYes = onYes;
        _onNo = onNo;

        _continueButton.gameObject.SetActive(false);
        _choicePanel.SetActive(true);

        UpdatePortrait(speaker, expression);
    }

    private IEnumerator TypeDialogue()
    {
        _dialogueText.ForceMeshUpdate();

        int characterCount = _dialogueText.textInfo.characterCount;

        float delay = _dialogueText.text == "..."
            ? _ellipsisCharacterDelay
            : _characterDelay;

        for (int i = 1; i <= characterCount; i++)
        {
            yield return new WaitForSecondsRealtime(
                Mathf.Max(delay, 0.001f)
            );

            _dialogueText.maxVisibleCharacters = i;
        }

        _isTyping = false;
        _typingCoroutine = null;
    }

    private void ContinueDialogue()
    {
        if (!IsOpen || !_continueButton.gameObject.activeInHierarchy)
        {
            return;
        }

        if (Time.frameCount == _dialogueStartFrame ||
            Time.frameCount == _lastContinueFrame)
        {
            return;
        }

        _lastContinueFrame = Time.frameCount;

        if (_isTyping)
        {
            FinishTyping();
            return;
        }

        if (_cutscenePortraitsActive || _textOnlyCutsceneActive)
        {
            _cutsceneLineAcknowledged = true;
            return;
        }

        CloseDialogue();
    }

    private void FinishTyping()
    {
        StopTyping();
        _dialogueText.maxVisibleCharacters = int.MaxValue;
    }

    private void StopTyping()
    {
        if (_typingCoroutine != null)
        {
            StopCoroutine(_typingCoroutine);
            _typingCoroutine = null;
        }

        _isTyping = false;
    }

    private void UpdatePortrait(
        string speaker,
        PhoebeExpression expression)
    {
        if (_textOnlyCutsceneActive)
        {
            if (_phoebePortrait != null)
                _phoebePortrait.SetActive(false);
            if (_cutscenePortraits != null)
                _cutscenePortraits.SetActive(false);
            return;
        }

        bool phoebeSpeaking = speaker == "Phoebe";

        if (_cutscenePortraitsActive)
        {
            if (_phoebePortrait != null)
            {
                _phoebePortrait.SetActive(false);
            }

            if (phoebeSpeaking && _cutscenePhoebeController != null)
            {
                _cutscenePhoebeController.SetExpression(expression);
            }

            StopFocusAnimation();

            _focusCoroutine = StartCoroutine(
                AnimatePortraitFocus(phoebeSpeaking)
            );

            return;
        }

        if (_phoebePortrait != null)
        {
            _phoebePortrait.SetActive(phoebeSpeaking);
        }

        if (phoebeSpeaking && _portraitController != null)
        {
            _portraitController.SetExpression(expression);
        }
    }

    private IEnumerator AnimatePortraitFocus(bool phoebeSpeaking)
    {
        float duration = Mathf.Max(0.01f, _focusTransitionDuration);

        Color phoebeStart = _cutscenePhoebeImage.color;
        Color ivyStart = _cutsceneIvyImage.color;

        Vector3 phoebeScaleStart =
            _cutscenePhoebeImage.rectTransform.localScale;

        Vector3 ivyScaleStart =
            _cutsceneIvyImage.rectTransform.localScale;

        Color phoebeTarget = phoebeSpeaking
            ? Color.white
            : _inactivePortraitColor;

        Color ivyTarget = phoebeSpeaking
            ? _inactivePortraitColor
            : Color.white;

        Vector3 phoebeScaleTarget = _phoebeBaseScale *
            (phoebeSpeaking ? _activePortraitScale : 1f);

        Vector3 ivyScaleTarget = _ivyBaseScale *
            (phoebeSpeaking ? 1f : _activePortraitScale);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 3f);

            _cutscenePhoebeImage.color =
                Color.Lerp(phoebeStart, phoebeTarget, t);

            _cutsceneIvyImage.color =
                Color.Lerp(ivyStart, ivyTarget, t);

            _cutscenePhoebeImage.rectTransform.localScale =
                Vector3.Lerp(phoebeScaleStart, phoebeScaleTarget, t);

            _cutsceneIvyImage.rectTransform.localScale =
                Vector3.Lerp(ivyScaleStart, ivyScaleTarget, t);

            yield return null;
        }

        _cutscenePhoebeImage.color = phoebeTarget;
        _cutsceneIvyImage.color = ivyTarget;

        _cutscenePhoebeImage.rectTransform.localScale = phoebeScaleTarget;
        _cutsceneIvyImage.rectTransform.localScale = ivyScaleTarget;

        _focusCoroutine = null;
    }

    private void StopFocusAnimation()
    {
        if (_focusCoroutine != null)
        {
            StopCoroutine(_focusCoroutine);
            _focusCoroutine = null;
        }
    }

    private void OpenDialogue()
    {
        if (IsOpen)
        {
            return;
        }

        IsOpen = true;

        if (_playerMovement != null)
        {
            _wasMovementEnabled = _playerMovement.enabled;
            _playerMovement.enabled = false;
        }

        _dialoguePanel.SetActive(true);
    }

    public void CloseDialogue()
    {
        if (!IsOpen)
        {
            return;
        }

        StopTyping();

        IsOpen = false;
        _textOnlyCutsceneActive = false;
        _dialoguePanel.SetActive(false);

        if (_cutscenePortraitsActive)
        {
            EndCutscenePortraits();
        }

        if (_phoebePortrait != null)
        {
            _phoebePortrait.SetActive(false);
        }

        _onYes = null;
        _onNo = null;

        if (_playerMovement != null)
        {
            _playerMovement.enabled = _wasMovementEnabled;
        }
    }

    private void ChooseYes()
    {
        Action callback = _onYes;
        CloseDialogue();
        callback?.Invoke();
    }

    private void ChooseNo()
    {
        Action callback = _onNo;
        CloseDialogue();
        callback?.Invoke();
    }

    private void OnDestroy()
    {
        StopTyping();
        StopFocusAnimation();

        _continueInputAction?.Disable();
        _continueInputAction?.Dispose();

        if (Instance == this)
        {
            Instance = null;
        }
    }
}
