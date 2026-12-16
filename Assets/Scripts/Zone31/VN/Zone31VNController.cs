using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum MemorySpeaker
{
    Narration,
    Phoebe,
    Ivy,
    Unknown
}

[Serializable]
public class MemoryVNLine
{
    public MemorySpeaker Speaker;

    [TextArea(2, 5)]
    public string Text;

    public PhoebeExpression PhoebeExpression;
    public IvyExpression IvyExpression;
    public bool IvyEyesClosed;

    [Header("Chibi Action")]
    public MemoryChibiAction ChibiAction;
    public bool ActionBeforeLine;
}

[Serializable]
public class MemoryVNScene
{
    public string Title;
    public Sprite Background;
    public bool ShowPhoebeChibi = true;
    public bool ShowIvyChibi = true;
    public MemoryVNLine[] Lines;
}

public class Zone31VNController : MonoBehaviour
{
    [Header("Canvas")]
    [SerializeField] private CanvasGroup _rootGroup;
    [SerializeField] private CanvasGroup _dialogueGroup;
    [SerializeField] private CanvasGroup _narrationGroup;
    [SerializeField] private CanvasGroup _portraitsGroup;
    [SerializeField] private CanvasGroup _chibiGroup;

    [Header("Images")]
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private Image _phoebePortraitImage;
    [SerializeField] private Image _ivyPortraitImage;
    [SerializeField] private Image _phoebeChibi;
    [SerializeField] private Image _ivyChibi;
    [SerializeField] private Image _fadeOverlay;

    [Header("Portrait Controllers")]
    [SerializeField] private PhoebePortraitController _phoebePortrait;
    [SerializeField] private IvyPortraitController _ivyPortrait;

    [Header("Chibi Director")]
    [SerializeField] private MemoryChibiDirector _chibiDirector;

    [Header("Text")]
    [SerializeField] private TMP_Text _speakerName;
    [SerializeField] private TMP_Text _dialogueText;
    [SerializeField] private TMP_Text _narrationText;

    [Header("Player")]
    [SerializeField] private PhoebeMovement _phoebeMovement;
    [SerializeField] private Rigidbody2D _playerBody;

    [Header("Settings")]
    [SerializeField] private float _characterDelay = 0.035f;
    [SerializeField] private float _transitionDuration = 0.2f;
    [SerializeField] private float _fadeDuration = 0.4f;
    [SerializeField] private Color _inactiveColor =
        new Color(0.46f, 0.46f, 0.52f, 1f);
    [SerializeField] private float _activeScale = 1.04f;

    [Header("Memories")]
    [SerializeField] private MemoryVNScene[] _memories =
        new MemoryVNScene[5];

    private bool _isPlaying;
    private bool _isTyping;
    private bool _skipTyping;
    private bool _advancePressed;
    private int _lineStartFrame;
    private Coroutine _focusRoutine;

    public bool IsPlaying => _isPlaying;

    private void Awake()
    {
        if (_rootGroup != null)
        {
            _rootGroup.alpha = 0f;
            _rootGroup.blocksRaycasts = false;
            _rootGroup.interactable = false;
        }

        if (_fadeOverlay != null)
        {
            SetFadeAlpha(1f);
            _fadeOverlay.raycastTarget = false;
        }
    }

    private void Update()
    {
        if (!_isPlaying || Keyboard.current == null)
            return;

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            Continue();
    }

    public IEnumerator PlayMemory(int index)
    {
        if (_isPlaying)
            yield break;

        if (_memories == null ||
            index < 0 ||
            index >= _memories.Length ||
            _memories[index] == null)
        {
            Debug.LogError("Zone31VN: Memory is missing.", this);
            yield break;
        }

        MemoryVNScene memory = _memories[index];

        if (memory.Lines == null || memory.Lines.Length == 0)
        {
            Debug.LogError("Zone31VN: Memory has no lines.", this);
            yield break;
        }

        _isPlaying = true;

        bool movementWasEnabled =
            _phoebeMovement != null &&
            _phoebeMovement.enabled;

        if (_phoebeMovement != null)
            _phoebeMovement.enabled = false;

        if (_playerBody != null)
            _playerBody.linearVelocity = Vector2.zero;

        if (_backgroundImage != null)
        {
            _backgroundImage.sprite = memory.Background;
            _backgroundImage.enabled = memory.Background != null;
        }

        if (_chibiDirector != null)
            _chibiDirector.ResetStage();

        if (_phoebeChibi != null)
            _phoebeChibi.gameObject.SetActive(memory.ShowPhoebeChibi);

        if (_ivyChibi != null)
            _ivyChibi.gameObject.SetActive(memory.ShowIvyChibi);

        _rootGroup.alpha = 1f;
        _rootGroup.blocksRaycasts = true;
        _rootGroup.interactable = true;

        _dialogueGroup.alpha = 0f;
        _narrationGroup.alpha = 0f;
        _portraitsGroup.alpha = 0f;
        _chibiGroup.alpha = 0f;

        _dialogueText.text = "";
        _narrationText.text = "";
        _speakerName.text = "";

        _dialogueText.maxVisibleCharacters = 0;
        _narrationText.maxVisibleCharacters = 0;

        SetFadeAlpha(1f);

        yield return FadeBlack(1f, 0f);

        MemorySpeaker previousSpeaker = MemorySpeaker.Narration;

        foreach (MemoryVNLine line in memory.Lines)
        {
            if (line == null)
                continue;

            bool isNarration =
                line.Speaker == MemorySpeaker.Narration;

            bool wasNarration =
                previousSpeaker == MemorySpeaker.Narration;

            if (isNarration != wasNarration ||
                previousSpeaker == MemorySpeaker.Narration)
            {
                yield return SwitchMode(isNarration);
            }

            if (_chibiDirector != null &&
                line.ActionBeforeLine)
            {
                yield return _chibiDirector.PlayAction(
                    line.ChibiAction
                );
            }

            if (!isNarration)
                UpdateSpeaker(line);

            TMP_Text targetText = isNarration
                ? _narrationText
                : _dialogueText;

            yield return TypeLine(targetText, line.Text);

            if (_chibiDirector != null &&
                !line.ActionBeforeLine)
            {
                yield return _chibiDirector.PlayAction(
                    line.ChibiAction
                );
            }

            previousSpeaker = line.Speaker;
        }

        yield return FadeBlack(0f, 1f);

        _rootGroup.alpha = 0f;
        _rootGroup.blocksRaycasts = false;
        _rootGroup.interactable = false;

        if (_phoebeMovement != null)
            _phoebeMovement.enabled = movementWasEnabled;

        _isPlaying = false;
    }

    private IEnumerator SwitchMode(bool narration)
    {
        float duration =
            Mathf.Max(0.01f, _transitionDuration);

        float elapsed = 0f;

        float dialogueStart = _dialogueGroup.alpha;
        float narrationStart = _narrationGroup.alpha;
        float portraitStart = _portraitsGroup.alpha;
        float chibiStart = _chibiGroup.alpha;

        float dialogueTarget = narration ? 0f : 1f;
        float narrationTarget = narration ? 1f : 0f;
        float portraitTarget = narration ? 0f : 1f;
        float chibiTarget = narration ? 0f : 1f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            _dialogueGroup.alpha =
                Mathf.Lerp(dialogueStart, dialogueTarget, t);

            _narrationGroup.alpha =
                Mathf.Lerp(narrationStart, narrationTarget, t);

            _portraitsGroup.alpha =
                Mathf.Lerp(portraitStart, portraitTarget, t);

            _chibiGroup.alpha =
                Mathf.Lerp(chibiStart, chibiTarget, t);

            yield return null;
        }

        _dialogueGroup.alpha = dialogueTarget;
        _narrationGroup.alpha = narrationTarget;
        _portraitsGroup.alpha = portraitTarget;
        _chibiGroup.alpha = chibiTarget;
    }

    private void UpdateSpeaker(MemoryVNLine line)
    {
        switch (line.Speaker)
        {
            case MemorySpeaker.Phoebe:
                _speakerName.text = "Phoebe";

                if (_phoebePortrait != null)
                    _phoebePortrait.SetExpression(
                        line.PhoebeExpression
                    );

                break;

            case MemorySpeaker.Ivy:
                _speakerName.text = "Ivy";

                if (_ivyPortrait != null)
                {
                    _ivyPortrait.SetExpression(
                        line.IvyExpression,
                        line.IvyEyesClosed
                    );
                }

                break;

            case MemorySpeaker.Unknown:
                _speakerName.text = "???";
                break;
        }

        if (_focusRoutine != null)
            StopCoroutine(_focusRoutine);

        _focusRoutine = StartCoroutine(
            AnimatePortraitFocus(line.Speaker)
        );
    }

    private IEnumerator AnimatePortraitFocus(
        MemorySpeaker speaker)
    {
        float duration =
            Mathf.Max(0.01f, _transitionDuration);

        float elapsed = 0f;

        Color phoebeStart = _phoebePortraitImage.color;
        Color ivyStart = _ivyPortraitImage.color;

        Vector3 phoebeScaleStart =
            _phoebePortraitImage.rectTransform.localScale;

        Vector3 ivyScaleStart =
            _ivyPortraitImage.rectTransform.localScale;

        bool phoebeSpeaking =
            speaker == MemorySpeaker.Phoebe;

        bool ivySpeaking =
            speaker == MemorySpeaker.Ivy ||
            speaker == MemorySpeaker.Unknown;

        Color phoebeTarget = phoebeSpeaking
            ? Color.white
            : _inactiveColor;

        Color ivyTarget = ivySpeaking
            ? Color.white
            : _inactiveColor;

        Vector3 phoebeScaleTarget = Vector3.one *
            (phoebeSpeaking ? _activeScale : 1f);

        Vector3 ivyScaleTarget = Vector3.one *
            (ivySpeaking ? _activeScale : 1f);

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = 1f - Mathf.Pow(1f - t, 3f);

            _phoebePortraitImage.color =
                Color.Lerp(phoebeStart, phoebeTarget, t);

            _ivyPortraitImage.color =
                Color.Lerp(ivyStart, ivyTarget, t);

            _phoebePortraitImage.rectTransform.localScale =
                Vector3.Lerp(
                    phoebeScaleStart,
                    phoebeScaleTarget,
                    t
                );

            _ivyPortraitImage.rectTransform.localScale =
                Vector3.Lerp(
                    ivyScaleStart,
                    ivyScaleTarget,
                    t
                );

            yield return null;
        }

        _focusRoutine = null;
    }

    private IEnumerator TypeLine(
        TMP_Text target,
        string message)
    {
        _advancePressed = false;
        _skipTyping = false;
        _isTyping = true;
        _lineStartFrame = Time.frameCount;

        target.maxVisibleCharacters = 0;
        target.text = message ?? "";
        target.ForceMeshUpdate();

        int count = target.textInfo.characterCount;

        for (int i = 1; i <= count; i++)
        {
            if (_skipTyping)
                break;

            target.maxVisibleCharacters = i;

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0.001f, _characterDelay)
            );
        }

        target.maxVisibleCharacters = int.MaxValue;
        _isTyping = false;
        _advancePressed = false;

        yield return new WaitUntil(() => _advancePressed);
    }

    private IEnumerator FadeBlack(float from, float to)
    {
        float duration =
            Mathf.Max(0.01f, _fadeDuration);

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);

            SetFadeAlpha(Mathf.Lerp(from, to, t));

            yield return null;
        }

        SetFadeAlpha(to);
    }

    private void SetFadeAlpha(float alpha)
    {
        if (_fadeOverlay == null)
            return;

        Color color = _fadeOverlay.color;
        color.a = alpha;
        _fadeOverlay.color = color;
    }

    public void Continue()
    {
        if (!_isPlaying ||
            Time.frameCount == _lineStartFrame)
            return;

        if (_isTyping)
        {
            _skipTyping = true;
            return;
        }

        _advancePressed = true;
    }
}
