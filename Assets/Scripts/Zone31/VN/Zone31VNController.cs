using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    [SerializeField] private Image _backgroundDimImage;

    [Header("Portrait Controllers")]
    [SerializeField] private PhoebePortraitController _phoebePortrait;
    [SerializeField] private IvyPortraitController _ivyPortrait;

    [Header("Memory 5 Portraits")]
    [SerializeField] private Sprite _memory5Silhouette;
    [SerializeField] private Sprite _memory5GhostNormal;
    [SerializeField] private Sprite _memory5GhostSad;
    [SerializeField] private Sprite _memory5GhostAngry;

    [Header("Memory 5 Finale")]
    [SerializeField] private Sprite[] _memory5BloodFrames = new Sprite[5];
    [SerializeField] private Image _memory5RedTint;
    [SerializeField] private TMP_Text _memory5FaultText;
    [SerializeField] private RectTransform[] _memory5ShakeTargets;
    [SerializeField] private float _bloodFrameDuration = 0.24f;
    [SerializeField] private float _bloodFinalFrameHold = 0.35f;
    [SerializeField] private float _memory5LookAtMeHold = 0.9f;
    [SerializeField] private float _memory5ZoomMultiplier = 1.55f;
    [SerializeField] private float _memory5ShakeStrength = 14f;
    [SerializeField] private float _memory5MaximumRedAlpha = 0.55f;
    [SerializeField] private float _memory5FaultTextDuration = 1.5f;
    [SerializeField] private bool _holdBlackAfterMemory5 = true;

    [Header("Scene Transition")]
    [SerializeField] private string _nextSceneName;

    [Header("Memory 5 Audio")]
    [SerializeField] private Zone31AudioDirector _audioDirector;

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

    [Header("Background Dimming")]
    [Range(0f, 1f)]
    [SerializeField] private float _firstTwoMemoriesDimAlpha = 0.4f;

    [Header("Memories")]
    [SerializeField] private MemoryVNScene[] _memories =
        new MemoryVNScene[5];

    private bool _isPlaying;
    private bool _skipMemory;
    public bool IsPlayingMemory => _isPlaying;
    private Button _replaySkip;
    private bool _isTyping;
    private bool _skipTyping;
    private bool _advancePressed;
    private int _lineStartFrame;
    private Coroutine _focusRoutine;
    private int _currentMemoryIndex = -1;
    private bool _ivyPortraitWasEnabled;
    private bool _ivyImageWasEnabled;
    private bool _memory5Revealed;
    private bool _memory5FinalePlayed;
    private bool _memory5FinaleLocked;
    private Sprite _ivySpriteBeforeMemory5;
    private Vector3 _ivyScaleBeforeMemory5;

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

        ResetMemory5FinaleVisuals();
    }

    
    private void Update()
    {
        if (!_isPlaying || Keyboard.current == null)
            return;

        if (Keyboard.current.kKey.wasPressedThisFrame)
        {
            SkipMemory();
            return;
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
            Continue();
    }


    public void SkipMemory()
    {
        if (!_isPlaying || _memory5FinaleLocked || _currentMemoryIndex == 4 || CheckpointSaveManager.Instance == null || !CheckpointSaveManager.Instance.HasSeenMemory(_currentMemoryIndex))
            return;

        _skipMemory = true;
        _skipTyping = true;
        _advancePressed = true;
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

        MemoryVNLine[] codeLines =
            MemoryVNDialogueData.GetLines(index);

        if (codeLines != null)
            memory.Lines = codeLines;

        if (memory.Lines == null || memory.Lines.Length == 0)
        {
            Debug.LogError("Zone31VN: Memory has no lines.", this);
            yield break;
        }

        _isPlaying = true;
        _skipMemory = false;
        _currentMemoryIndex = index;
        if (_rootGroup != null && index < 4 && CheckpointSaveManager.Instance != null && CheckpointSaveManager.Instance.HasSeenMemory(index))
        {
            if (_replaySkip == null)
            {
                _replaySkip=LWBFUI.Button(_rootGroup.transform,Vector2.zero,new Vector2(230,55),"Skip  [K]",SkipMemory);
                RectTransform rect=(RectTransform)_replaySkip.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(1,1);
                rect.anchoredPosition=new Vector2(-145,-48);
            }
            _replaySkip.gameObject.SetActive(true);
            _replaySkip.transform.SetAsLastSibling();
        }
        else if(_replaySkip!=null) _replaySkip.gameObject.SetActive(false);
        _memory5Revealed = false;
        _memory5FinalePlayed = false;
        _memory5FinaleLocked = false;

        if (index == 4)
            ResetMemory5FinaleVisuals();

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
            _backgroundImage.color = Color.white;
            _backgroundImage.enabled = memory.Background != null;
        }

        if (_backgroundDimImage != null)
        {
            bool shouldDim = index == 0 || index == 1;
            _backgroundDimImage.gameObject.SetActive(shouldDim);

            Color dimColor = Color.black;
            dimColor.a = shouldDim ? _firstTwoMemoriesDimAlpha : 0f;
            _backgroundDimImage.color = dimColor;
            _backgroundDimImage.raycastTarget = false;
        }

        if (index == 4)
        {
            if (_ivyPortrait != null)
            {
                _ivyPortraitWasEnabled = _ivyPortrait.enabled;
                _ivyPortrait.enabled = false;
            }

            if (_ivyPortraitImage != null)
            {
                _ivyImageWasEnabled = _ivyPortraitImage.enabled;
                _ivySpriteBeforeMemory5 = _ivyPortraitImage.sprite;
                _ivyScaleBeforeMemory5 = _ivyPortraitImage.rectTransform.localScale;
                _ivyPortraitImage.sprite = _memory5Silhouette;
                _ivyPortraitImage.enabled = _memory5Silhouette != null;
            }

            if (_memory5Silhouette == null)
                Debug.LogError("Zone31VN: Assign Ivy_Dark_Silhouette in Memory 5 Portraits.", this);
        }

        if (_chibiDirector != null)
            _chibiDirector.ResetStage(index);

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
            if (_skipMemory)
                break;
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

            if (index == 4 &&
                line.Speaker == MemorySpeaker.Ivy &&
                string.Equals(line.Text, "LOOK AT ME NOW, PHOEBE!", StringComparison.Ordinal))
            {
                string faultText = "IT IS ALL YOUR FAULT!";

                if (memory.Lines.Length > 0 &&
                    memory.Lines[memory.Lines.Length - 1] != null &&
                    !string.IsNullOrWhiteSpace(memory.Lines[memory.Lines.Length - 1].Text))
                {
                    faultText = memory.Lines[memory.Lines.Length - 1].Text;
                }

                _memory5FinaleLocked = true;
                yield return PlayMemory5Finale(line.Text, faultText);
                _memory5FinalePlayed = true;
                break;
            }

            TMP_Text targetText = isNarration
                ? _narrationText
                : _dialogueText;

            yield return TypeLine(targetText, line.Text);

            if (index == 4 &&
                !_skipMemory &&
                line.Speaker == MemorySpeaker.Phoebe &&
                line.Text == "Then show yourself!")
            {
                RevealMemory5Ghost();
            }

            if (_chibiDirector != null &&
                !line.ActionBeforeLine)
            {
                yield return _chibiDirector.PlayAction(
                    line.ChibiAction
                );
            }

            previousSpeaker = line.Speaker;
        }

        if (!_memory5FinalePlayed)
            yield return FadeBlack(0f, 1f);

        if (_skipMemory && _chibiDirector != null)
            _chibiDirector.ResetStage(index);

        CheckpointSaveManager.Instance?.MarkMemorySeen(index);
        bool holdOnBlack = index == 4 &&
            _memory5FinalePlayed &&
            _holdBlackAfterMemory5 &&
            !_skipMemory;

        if (holdOnBlack)
        {
            _rootGroup.alpha = 1f;
            _rootGroup.blocksRaycasts = true;
            _rootGroup.interactable = false;
            SetFadeAlpha(1f);

            if (string.IsNullOrWhiteSpace(_nextSceneName))
            {
                Debug.LogError("Zone31VN: Next Scene Name is empty. Assign the Zone 3.2 scene name in Inspector.", this);
            }
            else if (Application.CanStreamedLevelBeLoaded(_nextSceneName))
            {
                yield return new WaitForSecondsRealtime(.45f);
                SceneManager.LoadScene(_nextSceneName);
                yield break;
            }
            else
            {
                Debug.LogError("Zone31VN: Scene '" + _nextSceneName + "' is not included in the active Build Profile or its name is incorrect.", this);
            }
        }
        else
        {
            _rootGroup.alpha = 0f;
            _rootGroup.blocksRaycasts = false;
            _rootGroup.interactable = false;
        }

        if (index == 4)
        {
            if (_ivyPortraitImage != null)
            {
                _ivyPortraitImage.sprite = _ivySpriteBeforeMemory5;
                _ivyPortraitImage.rectTransform.localScale = _ivyScaleBeforeMemory5;
                _ivyPortraitImage.enabled = _ivyImageWasEnabled;
            }

            if (_ivyPortrait != null)
                _ivyPortrait.enabled = _ivyPortraitWasEnabled;

            if (!holdOnBlack)
                ResetMemory5FinaleVisuals();
        }

        if (_phoebeMovement != null && !holdOnBlack)
            _phoebeMovement.enabled = movementWasEnabled;

        if(_replaySkip!=null)_replaySkip.gameObject.SetActive(false);
        _currentMemoryIndex = -1;
        _isPlaying = false;
        _memory5FinaleLocked = false;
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

                if (_currentMemoryIndex == 4)
                {
                    SetMemory5GhostExpression(line.IvyExpression);
                }
                else if (_ivyPortrait != null)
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

    private void RevealMemory5Ghost()
    {
        _memory5Revealed = true;

        if (_audioDirector != null)
            _audioDirector.PlayGhostReveal();

        if (_ivyPortraitImage != null && _memory5GhostNormal != null)
        {
            _ivyPortraitImage.sprite = _memory5GhostNormal;
            _ivyPortraitImage.enabled = true;
        }
    }

    private void SetMemory5GhostExpression(IvyExpression expression)
    {
        if (!_memory5Revealed || _ivyPortraitImage == null)
            return;

        Sprite sprite;

        switch (expression)
        {
            case IvyExpression.Sad:
                sprite = _memory5GhostSad;
                break;

            case IvyExpression.Angry:
                sprite = _memory5GhostAngry;
                break;

            default:
                sprite = _memory5GhostNormal;
                break;
        }

        if (sprite != null)
        {
            _ivyPortraitImage.sprite = sprite;
            _ivyPortraitImage.enabled = true;
        }
    }

    private void ResetMemory5FinaleVisuals()
    {
        if (_memory5RedTint != null)
        {
            Color color = new Color(0.65f, 0.035f, 0.045f, 0f);
            _memory5RedTint.color = color;
            _memory5RedTint.raycastTarget = false;
        }

        if (_memory5FaultText != null)
        {
            _memory5FaultText.text = "IT IS ALL YOUR FAULT!";
            _memory5FaultText.gameObject.SetActive(false);
            _memory5FaultText.raycastTarget = false;
        }
    }

    private IEnumerator PlayMemory5Finale(string lookAtMeText, string faultText)
    {
        if (_audioDirector != null)
            _audioDirector.PlayRage();

        if (_focusRoutine != null)
        {
            StopCoroutine(_focusRoutine);
            _focusRoutine = null;
        }

        Color originalDialogueColor = _dialogueText != null
            ? _dialogueText.color
            : Color.white;

        if (_dialogueText != null)
        {
            _dialogueText.color = originalDialogueColor;
            _dialogueText.text = lookAtMeText;
            _dialogueText.maxVisibleCharacters = int.MaxValue;
        }

        if (_speakerName != null)
            _speakerName.text = "Ivy";

        RectTransform ivyRect = _ivyPortraitImage != null
            ? _ivyPortraitImage.rectTransform
            : null;

        Vector3 startScale = ivyRect != null
            ? ivyRect.localScale
            : Vector3.one;

        Vector3 targetScale = startScale *
            Mathf.Max(1f, _memory5ZoomMultiplier);

        RectTransform[] shakeTargets = _memory5ShakeTargets ??
            Array.Empty<RectTransform>();

        Vector2[] shakeOrigins = new Vector2[shakeTargets.Length];

        for (int i = 0; i < shakeTargets.Length; i++)
        {
            if (shakeTargets[i] != null)
                shakeOrigins[i] = shakeTargets[i].anchoredPosition;
        }

        int count = _memory5BloodFrames != null
            ? _memory5BloodFrames.Length
            : 0;

        if (count == 0)
            Debug.LogWarning("Memory 5 Finale: Blood sprites are not assigned.", this);

        float frameDuration = Mathf.Max(0.05f, _bloodFrameDuration);
        int totalFrames = Mathf.Max(1, count);

        for (int frame = 0; frame < totalFrames; frame++)
        {
            if (_ivyPortraitImage != null)
            {
                _ivyPortraitImage.color = Color.white;

                if (count > 0 && _memory5BloodFrames[frame] != null)
                    _ivyPortraitImage.sprite = _memory5BloodFrames[frame];
            }

            float elapsed = 0f;

            while (elapsed < frameDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / frameDuration);
                float progress = (frame + t) / totalFrames;

                if (ivyRect != null)
                    ivyRect.localScale = Vector3.Lerp(startScale, targetScale, progress);

                SetMemory5RedAlpha(_memory5MaximumRedAlpha * progress);
                yield return null;
            }
        }

        if (ivyRect != null)
            ivyRect.localScale = targetScale;

        SetMemory5RedAlpha(_memory5MaximumRedAlpha);

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, _bloodFinalFrameHold + _memory5LookAtMeHold));

        if (_dialogueText != null)
        {
            _dialogueText.text = faultText;
            _dialogueText.maxVisibleCharacters = int.MaxValue;
            _dialogueText.color = new Color(1f, 0.23f, 0.30f, 1f);
        }

        if (_speakerName != null)
            _speakerName.text = "Ivy";

        if (_audioDirector != null)
            _audioDirector.PlayFinalImpact();

        float textElapsed = 0f;
        float textDuration = Mathf.Max(0.1f, _memory5FaultTextDuration);

        while (textElapsed < textDuration)
        {
            textElapsed += Time.unscaledDeltaTime;
            ApplyMemory5Shake(shakeTargets, shakeOrigins, _memory5ShakeStrength);
            yield return null;
        }

        RestoreMemory5Shake(shakeTargets, shakeOrigins);
        yield return FadeBlack(0f, 1f);

        if (_dialogueText != null)
            _dialogueText.color = originalDialogueColor;
    }

    private void SetMemory5RedAlpha(float alpha)
    {
        if (_memory5RedTint == null)
            return;

        Color color = _memory5RedTint.color;
        color.a = Mathf.Clamp01(alpha);
        _memory5RedTint.color = color;
    }

    private void ApplyMemory5Shake(
        RectTransform[] targets,
        Vector2[] origins,
        float strength)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] == null)
                continue;

            targets[i].anchoredPosition = origins[i] +
                UnityEngine.Random.insideUnitCircle * strength;
        }
    }

    private void RestoreMemory5Shake(RectTransform[] targets, Vector2[] origins)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null)
                targets[i].anchoredPosition = origins[i];
        }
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

        if (_skipMemory)
        {
            _isTyping = false;
            yield break;
        }

        target.maxVisibleCharacters = 0;
        target.text = message ?? "";
        target.ForceMeshUpdate();

        int count = target.textInfo.characterCount;

        for (int i = 1; i <= count; i++)
        {
            if (_skipTyping || _skipMemory)
                break;

            target.maxVisibleCharacters = i;

            yield return new WaitForSecondsRealtime(
                Mathf.Max(0.001f, _characterDelay)
            );
        }

        target.maxVisibleCharacters = int.MaxValue;
        _isTyping = false;
        _advancePressed = false;

        yield return new WaitUntil(() => _advancePressed || _skipMemory);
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
            _memory5FinaleLocked ||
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
