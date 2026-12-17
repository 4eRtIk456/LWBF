using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HouseOpeningNarration : MonoBehaviour
{
    [Header("Camera")]
    [SerializeField] private Camera _mainCamera;
    [SerializeField] private float _zoomOutMultiplier = 1.3f;
    [SerializeField] private float _zoomInDuration = 9f;

    [Header("Narration UI")]
    [SerializeField] private CanvasGroup _narrationGroup;
    [SerializeField] private TMP_Text _narrationText;
    [SerializeField] private Button _continueButton;
    [SerializeField] private float _characterDelay = 0.035f;

    [Header("Fade")]
    [SerializeField] private CanvasGroup _blackFadeGroup;
    [SerializeField] private float _fadeToBlackDuration = 1f;
    [SerializeField] private float _blackHoldDuration = 0.5f;
    [SerializeField] private float _fadeFromBlackDuration = 1.25f;

    private readonly string[] _lines =
    {
        "This is a story about a little witch.",
        "Her name is Phoebe.",
        "And there she is... still fast asleep.",
        "Every day, Phoebe follows the same routine.",
        "She spends her days brewing potions for her customers.",
        "But today... something unusual is about to happen."
    };

    private bool _isPlaying;
    private bool _acceptInput;
    private bool _advanceRequested;
    private float _normalCameraSize;
    private Coroutine _zoomCoroutine;

    public bool HasPlayed { get; private set; }

    public bool CanPlay =>
        isActiveAndEnabled &&
        _mainCamera != null &&
        _narrationGroup != null &&
        _narrationText != null &&
        _blackFadeGroup != null;

    private void Awake()
    {
        if (_mainCamera == null)
        {
            _mainCamera = Camera.main;
        }

        if (_narrationGroup != null)
        {
            _narrationGroup.alpha = 0f;
            _narrationGroup.blocksRaycasts = false;
            _narrationGroup.interactable = false;
        }

        if (_blackFadeGroup != null)
        {
            _blackFadeGroup.alpha = 0f;
            _blackFadeGroup.blocksRaycasts = false;
            _blackFadeGroup.interactable = false;
        }

        if (_continueButton != null)
        {
            _continueButton.onClick.AddListener(OnContinue);
        }
    }

    private void OnDestroy()
    {
        if (_continueButton != null)
        {
            _continueButton.onClick.RemoveListener(OnContinue);
        }
    }

    private void Update()
    {
        if (!_isPlaying || !_acceptInput)
        {
            return;
        }

        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            _advanceRequested = true;
        }
    }

    private void OnContinue()
    {
        if (_isPlaying && _acceptInput)
        {
            _advanceRequested = true;
        }
    }

    public IEnumerator PlayOpening()
    {
        if (HasPlayed || !CanPlay)
        {
            yield break;
        }

        HasPlayed = true;
        _isPlaying = true;
        _normalCameraSize = _mainCamera.orthographicSize;
        _mainCamera.orthographicSize =
            _normalCameraSize * Mathf.Max(1f, _zoomOutMultiplier);

        _narrationGroup.alpha = 1f;
        _narrationGroup.interactable = true;
        _narrationGroup.blocksRaycasts = true;
        _blackFadeGroup.alpha = 0f;

        _zoomCoroutine = StartCoroutine(ZoomIn());

        foreach (string line in _lines)
        {
            yield return ShowNarrationLine(line);
        }

        _acceptInput = false;
        yield return FadeGroup(_blackFadeGroup, 0f, 1f, _fadeToBlackDuration);

        _narrationGroup.alpha = 0f;
        _narrationGroup.interactable = false;
        _narrationGroup.blocksRaycasts = false;
        _narrationText.text = "";

        if (_zoomCoroutine != null)
        {
            StopCoroutine(_zoomCoroutine);
            _zoomCoroutine = null;
        }

        _mainCamera.orthographicSize = _normalCameraSize;
        _isPlaying = false;
    }

    public IEnumerator RevealAfterWake()
    {
        if (!HasPlayed || _blackFadeGroup == null)
        {
            yield break;
        }

        _blackFadeGroup.alpha = 1f;

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, _blackHoldDuration)
        );

        yield return FadeGroup(
            _blackFadeGroup,
            1f,
            0f,
            _fadeFromBlackDuration
        );
    }

    private IEnumerator ZoomIn()
    {
        float startSize = _mainCamera.orthographicSize;
        float duration = Mathf.Max(0.01f, _zoomInDuration);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);
            _mainCamera.orthographicSize = Mathf.Lerp(
                startSize,
                _normalCameraSize,
                t
            );
            yield return null;
        }

        _mainCamera.orthographicSize = _normalCameraSize;
        _zoomCoroutine = null;
    }

    private IEnumerator ShowNarrationLine(string line)
    {
        _advanceRequested = false;
        _acceptInput = false;
        _narrationText.text = line;
        _narrationText.maxVisibleCharacters = 0;
        _narrationText.ForceMeshUpdate();

        int characterCount = _narrationText.textInfo.characterCount;
        int visibleCharacters = 0;
        float delay = Mathf.Max(0.005f, _characterDelay);
        float nextCharacterTime = 0f;

        yield return null;
        _acceptInput = true;

        while (visibleCharacters < characterCount)
        {
            if (_advanceRequested)
            {
                _advanceRequested = false;
                break;
            }

            nextCharacterTime += Time.unscaledDeltaTime;

            if (nextCharacterTime >= delay)
            {
                visibleCharacters++;
                _narrationText.maxVisibleCharacters = visibleCharacters;
                nextCharacterTime = 0f;
            }

            yield return null;
        }

        _narrationText.maxVisibleCharacters = int.MaxValue;
        _advanceRequested = false;

        yield return null;

        while (!_advanceRequested)
        {
            yield return null;
        }

        _advanceRequested = false;
        _acceptInput = false;
    }

    private IEnumerator FadeGroup(
        CanvasGroup group,
        float startAlpha,
        float endAlpha,
        float duration)
    {
        float elapsed = 0f;
        float safeDuration = Mathf.Max(0.01f, duration);
        group.alpha = startAlpha;

        while (elapsed < safeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / safeDuration);
            t = t * t * (3f - 2f * t);
            group.alpha = Mathf.Lerp(startAlpha, endAlpha, t);
            yield return null;
        }

        group.alpha = endAlpha;
    }
}
