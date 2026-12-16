using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public enum IvyExpression
{
    Neutral,
    Serious,
    Happy,
    Angry,
    Hurt,
    Sad
}

public class IvyPortraitController : MonoBehaviour
{
    [Header("Portrait")]
    [SerializeField] private Image _portraitImage;

    [Header("Neutral")]
    [SerializeField] private Sprite _neutral;
    [SerializeField] private Sprite _neutralClosed;

    [Header("Serious")]
    [SerializeField] private Sprite _serious;
    [SerializeField] private Sprite _seriousClosed;

    [Header("Happy")]
    [SerializeField] private Sprite _happy;
    [SerializeField] private Sprite _happyClosed;

    [Header("Angry")]
    [SerializeField] private Sprite _angry;
    [SerializeField] private Sprite _angryClosed;

    [Header("Hurt")]
    [SerializeField] private Sprite _hurt;
    [SerializeField] private Sprite _hurtClosed;

    [Header("Sad")]
    [SerializeField] private Sprite _sad;
    [SerializeField] private Sprite _sadClosed;

    [Header("Blink")]
    [SerializeField] private float _minimumBlinkInterval = 3f;
    [SerializeField] private float _maximumBlinkInterval = 4f;
    [SerializeField] private float _blinkDuration = 0.15f;

    private IvyExpression _currentExpression = IvyExpression.Neutral;
    private bool _eyesClosed;
    private Coroutine _blinkCoroutine;

    private void Awake()
    {
        if (_portraitImage == null)
            _portraitImage = GetComponent<Image>();

        RefreshPortrait();
    }

    private void OnEnable()
    {
        RefreshPortrait();
        _blinkCoroutine = StartCoroutine(BlinkRoutine());
    }

    private void OnDisable()
    {
        if (_blinkCoroutine != null)
        {
            StopCoroutine(_blinkCoroutine);
            _blinkCoroutine = null;
        }
    }

    public void SetExpression(IvyExpression expression, bool eyesClosed = false)
    {
        _currentExpression = expression;
        _eyesClosed = eyesClosed;

        if (_blinkCoroutine != null)
        {
            StopCoroutine(_blinkCoroutine);
            _blinkCoroutine = null;
        }

        RefreshPortrait();

        if (isActiveAndEnabled)
            _blinkCoroutine = StartCoroutine(BlinkRoutine());
    }

    private IEnumerator BlinkRoutine()
    {
        while (true)
        {
            float delay = Random.Range(
                _minimumBlinkInterval,
                _maximumBlinkInterval
            );

            yield return new WaitForSecondsRealtime(delay);

            if (_eyesClosed)
                continue;

            Sprite closed = GetClosedSprite();

            if (closed == null)
                continue;

            _portraitImage.sprite = closed;

            yield return new WaitForSecondsRealtime(_blinkDuration);

            RefreshPortrait();
        }
    }

    private void RefreshPortrait()
    {
        if (_portraitImage == null)
            return;

        Sprite sprite = _eyesClosed
            ? GetClosedSprite()
            : GetOpenSprite();

        if (sprite == null)
            sprite = GetOpenSprite();

        _portraitImage.sprite = sprite;
    }

    private Sprite GetOpenSprite()
    {
        switch (_currentExpression)
        {
            case IvyExpression.Serious:
                return _serious;
            case IvyExpression.Happy:
                return _happy;
            case IvyExpression.Angry:
                return _angry;
            case IvyExpression.Hurt:
                return _hurt;
            case IvyExpression.Sad:
                return _sad;
            default:
                return _neutral;
        }
    }

    private Sprite GetClosedSprite()
    {
        switch (_currentExpression)
        {
            case IvyExpression.Serious:
                return _seriousClosed;
            case IvyExpression.Happy:
                return _happyClosed;
            case IvyExpression.Angry:
                return _angryClosed;
            case IvyExpression.Hurt:
                return _hurtClosed;
            case IvyExpression.Sad:
                return _sadClosed;
            default:
                return _neutralClosed;
        }
    }
}
